"""Tests con un backup inventado. Correr desde scripts/mudanza: python -m unittest"""

import json
import sqlite3
import tempfile
import unittest
import zipfile
from contextlib import closing
from pathlib import Path

from mudar import MudanzaError, mudar, to_amount, to_color

SOURCE_SCHEMA = """
CREATE TABLE account (uid TEXT, created TEXT, title TEXT, color INTEGER, currencyCode TEXT,
  ignoreInBalance INTEGER, isRemoved INTEGER, position INTEGER);
CREATE TABLE account_balance (uid TEXT, value INTEGER);
CREATE TABLE category (uid TEXT, created TEXT, title TEXT, type TEXT, color INTEGER, isRemoved INTEGER, position INTEGER);
CREATE TABLE `transaction` (uid TEXT, created TEXT, type TEXT, amountInAccountCurrency INTEGER,
  date TEXT, comment TEXT, isRemoved INTEGER);
CREATE TABLE transfer (uid TEXT, created TEXT, fromAmount INTEGER, toAmount INTEGER, date TEXT, comment TEXT, isRemoved INTEGER);
CREATE TABLE sync_link (entityType TEXT, entityUid TEXT, otherType TEXT, otherUid TEXT, isRemoved INTEGER);
"""

# Las columnas que usa el script, como las crean las migraciones.
TARGET_SCHEMA = """
CREATE TABLE Accounts (Id INTEGER PRIMARY KEY, Name TEXT NOT NULL, CurrencyCode TEXT NOT NULL, InitialBalance TEXT NOT NULL,
  IncludeInBalanceGlobal INTEGER NOT NULL, IsPrincipal INTEGER NOT NULL, Icon_Code TEXT NOT NULL,
  Icon_ColorHex TEXT NOT NULL, CreatedAt TEXT NOT NULL, LastModifiedAt TEXT, IsDeleted INTEGER NOT NULL);
CREATE TABLE Categories (Id INTEGER PRIMARY KEY, Name TEXT NOT NULL, IsIncome INTEGER NOT NULL, IsDefault INTEGER NOT NULL,
  SortOrder INTEGER NOT NULL, Icon_Code TEXT NOT NULL, Icon_ColorHex TEXT NOT NULL, CreatedAt TEXT NOT NULL,
  LastModifiedAt TEXT, IsDeleted INTEGER NOT NULL);
CREATE TABLE Transactions (Id INTEGER PRIMARY KEY, AccountId INTEGER NOT NULL REFERENCES Accounts, Amount TEXT NOT NULL,
  CategoryId INTEGER REFERENCES Categories, CreatedAt TEXT NOT NULL, Description TEXT, EffectiveDate TEXT NOT NULL,
  IsDeleted INTEGER NOT NULL, IsIncome INTEGER NOT NULL, LastModifiedAt TEXT,
  SignedAmount AS (CASE WHEN IsIncome = 1 THEN Amount ELSE -Amount END) STORED, TransactionSourceId INTEGER NOT NULL);
CREATE TABLE Transfers (Id INTEGER PRIMARY KEY, OriginTransactionId INTEGER NOT NULL REFERENCES Transactions,
  DestinationTransactionId INTEGER NOT NULL REFERENCES Transactions, EffectiveDate TEXT NOT NULL, Description TEXT,
  CreatedAt TEXT NOT NULL, LastModifiedAt TEXT, IsDeleted INTEGER NOT NULL);
CREATE TABLE CreditCards (Id INTEGER PRIMARY KEY);
CREATE TABLE RecurringTransactions (Id INTEGER PRIMARY KEY);
INSERT INTO Categories VALUES (1, 'Otros', 1, 1, 0, 'others', '#FD2D00', '2026-01-01 00:00:00', NULL, 0),
  (2, 'Otros', 0, 1, 0, 'others', '#FD2D00', '2026-01-01 00:00:00', NULL, 0);
"""

CREATED = "2024-01-01T12:00:00.500Z"


class MudarTest(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.folder = Path(folder.name)
        self.target = self.folder / "destino.db"
        with closing(sqlite3.connect(self.target)) as db:
            db.executescript(TARGET_SCHEMA)

        self.source = sqlite3.connect(self.folder / "MyFinance.db")
        self.addCleanup(self.source.close)
        self.source.executescript(SOURCE_SCHEMA)
        self.equivalences = {
            "cuentas": {
                "main": {"nombre": "Principal", "destino": "mudar", "icono": "money-bag"},
                "ahorro": {"nombre": "Ahorro", "destino": "mudar", "icono": "savings"},
                "vieja": {"nombre": "Vieja", "destino": "eliminada"},
                "prueba": {"nombre": "Prueba", "destino": "descartar"},
            },
            "categorias": {
                "comida": {"nombre": "Comida", "destino": "mudar", "icono": "food"},
                "otros": {"nombre": "Otros", "destino": "sistema"},
                "sueldo": {"nombre": "Sueldo", "destino": "mudar", "icono": "salary"},
            },
            "transferenciasConEliminadas": {"nombre": "Entre cuentas", "icono": "transfer", "color": "#8B5CF6"},
        }
        self.add_account("main", "", 72450)
        self.add_account("ahorro", "Ahorro", 30000, ignored=1)
        self.add_account("vieja", "Vieja", 999, removed=1)  # Su saldo guardado no se usa.
        self.add_account("prueba", "Prueba", 500, currency="EUR")
        for uid, title, kind in (("comida", "Comida", "Expense"), ("otros", "Otros", "Expense"), ("sueldo", "Sueldo", "Income")):
            position = {"comida": 7, "otros": 3, "sueldo": 5}[uid]
            self.source.execute("INSERT INTO category VALUES (?, ?, ?, ?, 4285518540, 0, ?)", (uid, CREATED, title, kind, position))
        self.add_transaction("t0", "main", 5000, "Income", None, date="2022-08-24")
        self.add_transaction("t1", "main", 100000, "Income", "sueldo")
        self.add_transaction("t2", "main", 1050, "Expense", "comida", comment=" Cena ")
        self.add_transaction("t3", "main", 2000, "Expense", "otros")
        self.add_transaction("t4", "vieja", 4000, "Income", None)
        self.add_transaction("t5", "vieja", 4000, "Expense", "comida", date="2023-05-01")
        self.add_transaction("t6", "prueba", 500, "Income", None)
        self.add_transaction("t8", "main", 1, "Income", None, comment=" ")
        self.add_transaction("t9", "main", 1, "Expense", None)
        self.add_transaction("t7", "main", 777, "Expense", "comida", removed=1)
        self.add_transfer("r1", "main", "ahorro", 30000)
        self.add_transfer("r2", "main", "vieja", 1500)
        self.add_transfer("r3", "vieja", "main", 2000)

    def add_account(self, uid, title, balance, currency="ARS", ignored=0, removed=0):
        self.source.execute("INSERT INTO account VALUES (?, ?, ?, 4294918979, ?, ?, ?, 0)",
                            (uid, CREATED, title, currency, ignored, removed))
        self.source.execute("INSERT INTO account_balance VALUES (?, ?)", (uid, balance))

    def link(self, entity_type, uid, other_type, other_uid, removed=0):
        self.source.execute("INSERT INTO sync_link VALUES (?, ?, ?, ?, ?)", (entity_type, uid, other_type, other_uid, removed))

    def add_transaction(self, uid, account, cents, kind, category, date="2024-02-10", comment="", removed=0):
        self.source.execute("INSERT INTO `transaction` VALUES (?, ?, ?, ?, ?, ?, ?)",
                            (uid, CREATED, kind, cents, date, comment, removed))
        self.link("Transaction", uid, "Account", account)
        if category:
            self.link("Transaction", uid, "Category", category)

    def add_transfer(self, uid, origin, destination, cents):
        self.source.execute("INSERT INTO transfer VALUES (?, ?, ?, NULL, '2024-03-01', 'Guardo', 0)", (uid, CREATED, cents))
        self.link("Transfer", uid, "FromAccount", origin)
        self.link("Transfer", uid, "ToAccount", destination)

    def run_mudanza(self):
        self.source.commit()
        backup = self.folder / "prueba.mmbackup"
        with open(backup, "wb") as file:
            file.write(b"\x08" * 8)
            with zipfile.ZipFile(file, "w") as archive:
                archive.write(self.folder / "MyFinance.db", "MyFinance.db")
        equivalences = self.folder / "equivalencias.json"
        equivalences.write_text(json.dumps(self.equivalences), encoding="utf-8")
        return mudar(backup, equivalences, self.target)

    def query(self, sql):
        with closing(sqlite3.connect(self.target)) as db:
            return db.execute(sql).fetchall()

    def assert_stops(self, text):
        with self.assertRaises(MudanzaError) as caught:
            self.run_mudanza()
        self.assertIn(text, str(caught.exception))
        self.assertEqual(self.query("SELECT COUNT(*) FROM Transactions"), [(0,)])

    def test_copies_accounts(self):
        self.run_mudanza()
        self.assertEqual(
            self.query("SELECT Name, IsPrincipal, IncludeInBalanceGlobal, InitialBalance, Icon_Code, Icon_ColorHex, CreatedAt FROM Accounts"),
            [("Principal", 1, 1, "0.0", "money-bag", "#FF4343", "2024-01-01 12:00:00"),
             ("Ahorro", 0, 0, "0.0", "savings", "#FF4343", "2024-01-01 12:00:00")])

    def test_balances_match(self):
        self.run_mudanza()
        self.assertEqual(
            self.query("SELECT a.Name, ROUND(SUM(t.SignedAmount), 2) FROM Accounts a JOIN Transactions t ON t.AccountId = a.Id GROUP BY a.Id"),
            [("Principal", 724.5), ("Ahorro", 300.0)])

    def test_transactions_keep_category_date_and_description(self):
        self.run_mudanza()
        self.assertEqual(
            self.query("SELECT t.Amount, t.EffectiveDate, t.Description, c.Name, c.IsDefault, t.TransactionSourceId"
                       " FROM Transactions t JOIN Categories c ON c.Id = t.CategoryId WHERE c.Name <> 'Entre cuentas' ORDER BY t.Id"),
            [("1000.0", "2024-02-10", None, "Sueldo", 0, 1),
             ("10.5", "2024-02-10", "Cena", "Comida", 0, 1),
             ("20.0", "2024-02-10", None, "Otros", 1, 1)])

    def test_categories_keep_their_order(self):
        self.run_mudanza()
        self.assertEqual(
            self.query("SELECT Name, SortOrder FROM Categories WHERE NOT IsIncome ORDER BY SortOrder"),
            [("Otros", 0), ("Comida", 1), ("Entre cuentas", 2)])

    def test_transactions_without_category_are_adjustments_with_their_date(self):
        self.run_mudanza()
        self.assertEqual(
            self.query("SELECT Amount, EffectiveDate, Description, CategoryId FROM Transactions WHERE TransactionSourceId = 3"),
            [("50.0", "2022-08-24", "Saldo inicial", None),
             ("0.01", "2024-02-10", "Ajuste de saldo", None),
             ("0.01", "2024-02-10", "Ajuste de saldo", None)])

    def test_transfers_with_a_removed_account_become_transactions(self):
        self.run_mudanza()
        self.assertEqual(
            self.query("SELECT t.AccountId, t.SignedAmount, t.EffectiveDate, t.Description, c.IsIncome, c.Icon_Code, t.TransactionSourceId"
                       " FROM Transactions t JOIN Categories c ON c.Id = t.CategoryId WHERE c.Name = 'Entre cuentas' ORDER BY t.Id"),
            [(1, -15.0, "2024-03-01", "Transferencia a Vieja (cuenta eliminada): Guardo", 0, "transfer", 1),
             (1, "20.0", "2024-03-01", "Transferencia desde Vieja (cuenta eliminada): Guardo", 1, "transfer", 1)])

    def test_removed_and_discarded_accounts_are_not_copied(self):
        self.run_mudanza()
        self.assertEqual(self.query("SELECT COUNT(*) FROM Accounts"), [(2,)])
        self.assertEqual(self.query("SELECT COUNT(*) FROM Transactions WHERE Amount IN ('40.0', '5.0')"), [(0,)])

    def test_transfers_between_moved_accounts(self):
        self.run_mudanza()
        self.assertEqual(
            self.query("SELECT o.AccountId, d.AccountId, o.Amount, o.IsIncome, d.IsIncome, r.Description FROM Transfers r"
                       " JOIN Transactions o ON o.Id = r.OriginTransactionId"
                       " JOIN Transactions d ON d.Id = r.DestinationTransactionId"),
            [(1, 2, "300.0", 0, 1, "Guardo")])

    def test_stops_with_an_unknown_category(self):
        del self.equivalences["categorias"]["comida"]
        self.assert_stops("Categoría sin equivalencia: Comida")

    def test_stops_with_an_unknown_account(self):
        del self.equivalences["cuentas"]["ahorro"]
        self.assert_stops("Cuenta sin equivalencia: Ahorro")

    def test_stops_when_the_stored_balance_does_not_match(self):
        self.source.execute("UPDATE account_balance SET value = 1 WHERE uid = 'ahorro'")
        self.assert_stops("no dan el saldo que guarda el backup")

    def test_stops_with_a_transfer_to_a_discarded_account(self):
        self.add_transfer("x", "main", "prueba", 100)
        self.assert_stops("una cuenta que se muda y una descartada")

    def test_stops_with_a_transfer_between_currencies(self):
        self.add_account("dolares", "Dolares", 100, currency="USD")
        self.equivalences["cuentas"]["dolares"] = {"nombre": "Dolares", "destino": "mudar", "icono": "dollar"}
        self.add_transfer("x", "main", "dolares", 100)
        self.assert_stops("entre monedas distintas")

    def test_stops_with_an_unsupported_currency(self):
        self.equivalences["cuentas"]["prueba"] = {"nombre": "Prueba", "destino": "mudar", "icono": "bank"}
        self.assert_stops("SmartPocket no tiene la moneda EUR")

    def test_stops_without_an_amount_or_an_account(self):
        self.add_transaction("x", "main", None, "Expense", "comida")
        self.add_transaction("y", "main", 100, "Expense", "comida")
        self.source.execute("UPDATE sync_link SET isRemoved = 1 WHERE entityUid = 'y' AND otherType = 'Account'")
        self.assert_stops("sin un monto mayor a cero")
        self.assert_stops("con 0 cuentas")

    def test_stops_with_a_long_description(self):
        self.add_transaction("x", "main", 100, "Expense", "comida", comment="a" * 301)
        self.assert_stops("más de 300 caracteres")

    def test_stops_when_the_target_has_data(self):
        self.run_mudanza()
        before = self.query("SELECT COUNT(*) FROM Transactions")
        with self.assertRaises(MudanzaError):
            self.run_mudanza()
        self.assertEqual(self.query("SELECT COUNT(*) FROM Transactions"), before)

    def test_formats(self):
        self.assertEqual([to_amount(cents) for cents in (1, 10, 100, 123456)], ["0.01", "0.1", "1.0", "1234.56"])
        self.assertEqual(to_color(4285518540), "#6FD2CC")


if __name__ == "__main__":
    unittest.main()
