"""Arma una base de SmartPocket con el historial de un backup de Gestor de Gastos.

Uso: python mudar.py <backup.mmbackup> <equivalencias.json> <base.db>

La base tiene que estar recién creada con las migraciones. Si algo no cuadra, no escribe nada.
Ver docs/planning/mudanza/spec.md.
"""

import json
import sqlite3
import sys
import tempfile
import zipfile
from collections import Counter, defaultdict
from contextlib import closing
from datetime import date, datetime, timezone
from decimal import Decimal
from pathlib import Path

MOVE, CLOSED, DISCARD, SYSTEM = "mudar", "eliminada", "descartar", "sistema"
MAIN_ACCOUNT = "main"
MANUAL_ENTRY, TRANSFER, SYSTEM_ADJUSTMENT = 1, 2, 3
CURRENCIES = {"ARS", "USD"}
MAX_TRANSACTION_DESCRIPTION, MAX_TRANSFER_DESCRIPTION = 300, 1000
INITIAL_BALANCE_DESCRIPTION, ADJUSTMENT_DESCRIPTION = "Saldo inicial", "Ajuste de saldo"


class MudanzaError(Exception):
    def __init__(self, problems):
        super().__init__("\n".join(f"- {problem}" for problem in problems))
        self.problems = problems


# --- Lectura del backup ---


def read_backup(path):
    """Devuelve cuentas, categorías, transacciones y transferencias, con sus vínculos vigentes."""
    with tempfile.TemporaryDirectory() as folder:
        with zipfile.ZipFile(path) as backup:
            backup.extract("MyFinance.db", folder)
        with closing(sqlite3.connect(Path(folder, "MyFinance.db"))) as db:
            db.row_factory = sqlite3.Row
            links = defaultdict(list)
            for row in db.execute(
                "SELECT entityType, entityUid, otherType, otherUid FROM sync_link"
                " WHERE isRemoved = 0 AND entityType IN ('Transaction', 'Transfer')"
            ):
                links[row["entityType"], row["entityUid"], row["otherType"]].append(row["otherUid"])

            def linked(entity_type, row, **other_types):
                return dict(row) | {
                    key: links[entity_type, row["uid"], other_type]
                    for key, other_type in other_types.items()
                }

            def rows(table, order):
                return db.execute(f"SELECT * FROM `{table}` WHERE isRemoved = 0 ORDER BY {order}")

            return {
                "accounts": {
                    row["uid"]: dict(row)
                    for row in db.execute(
                        "SELECT a.*, b.value AS balance FROM account a"
                        " LEFT JOIN account_balance b ON b.uid = a.uid ORDER BY a.position"
                    )
                },
                "categories": {row["uid"]: dict(row) for row in rows("category", "type, position")},
                "transactions": [
                    linked("Transaction", row, accounts="Account", categories="Category")
                    for row in rows("transaction", "date, created")
                ],
                "transfers": [
                    linked("Transfer", row, origins="FromAccount", destinations="ToAccount")
                    for row in rows("transfer", "date, created")
                ],
            }


def closed_transfer_description(item, closed_name, is_income):
    """Una transferencia con una cuenta eliminada se copia sin esa cuenta: la descripción dice cuál era."""
    text = f"Transferencia {'desde' if is_income else 'a'} {closed_name} (cuenta eliminada)"
    comment = (item["comment"] or "").strip()
    return f"{text}: {comment}" if comment else text


# --- Revisión ---


def find_problems(source, equivalences):
    accounts, categories = source["accounts"], source["categories"]
    account_map, category_map = equivalences["cuentas"], equivalences["categorias"]
    problems = []

    used = {uid for item in source["transactions"] for uid in item["accounts"]}
    used |= {uid for item in source["transfers"] for uid in item["origins"] + item["destinations"]}
    for uid in used - accounts.keys():
        problems.append(f"Hay movimientos de una cuenta que no existe: {uid}")
    for uid, account in accounts.items():
        if uid not in account_map:
            if uid in used or not account["isRemoved"]:
                problems.append(f"Cuenta sin equivalencia: {account['title'] or uid}")
        elif account_map[uid]["destino"] == MOVE and account["currencyCode"] not in CURRENCIES:
            problems.append(f"SmartPocket no tiene la moneda {account['currencyCode']}: {account['title']}")
    for uid, category in categories.items():
        if uid not in category_map:
            problems.append(f"Categoría sin equivalencia: {category['title']} ({category['type']})")
    if account_map.get(MAIN_ACCOUNT, {}).get("destino") != MOVE or MAIN_ACCOUNT not in accounts:
        problems.append("La cuenta principal tiene que mudarse")
    if problems:
        return problems

    def target(uid):
        return account_map[uid]["destino"]

    def check(item, amount, label, max_description):
        if not amount or amount < 0:
            problems.append(f"{label} sin un monto mayor a cero")
        if len(item["comment"] or "") > max_description:
            problems.append(f"{label} con una descripción de más de {max_description} caracteres")
        if item["date"] > date.today().isoformat():
            problems.append(f"{label} con fecha futura")

    for item in source["transactions"]:
        label = f"Transacción del {item['date']} ({item['uid']})"
        if len(item["accounts"]) != 1:
            problems.append(f"{label} con {len(item['accounts'])} cuentas")
            continue
        if target(item["accounts"][0]) != MOVE:
            continue
        check(item, item["amountInAccountCurrency"], label, MAX_TRANSACTION_DESCRIPTION)
        if len(item["categories"]) > 1:
            problems.append(f"{label} con más de una categoría")
        elif item["categories"]:
            category = categories.get(item["categories"][0])
            if category is None:
                problems.append(f"{label} con una categoría eliminada")
            elif category["type"] != item["type"]:
                problems.append(f"{label} es {item['type']} y su categoría es {category['type']}")

    for item in source["transfers"]:
        label = f"Transferencia del {item['date']} ({item['uid']})"
        if len(item["origins"]) != 1 or len(item["destinations"]) != 1:
            problems.append(f"{label} sin un origen y un destino")
            continue
        origin, destination = item["origins"][0], item["destinations"][0]
        targets = {target(origin), target(destination)}
        if MOVE not in targets:
            continue
        if DISCARD in targets:
            problems.append(f"{label} entre una cuenta que se muda y una descartada")
            continue
        check(item, item["fromAmount"], label, MAX_TRANSFER_DESCRIPTION)
        if accounts[origin]["currencyCode"] != accounts[destination]["currencyCode"]:
            problems.append(f"{label} entre monedas distintas")
        elif item["toAmount"] not in (None, item["fromAmount"]):
            problems.append(f"{label} con montos distintos en origen y destino")
        if CLOSED in targets:
            is_income = target(destination) == MOVE
            closed_name = account_map[origin if is_income else destination]["nombre"]
            if len(closed_transfer_description(item, closed_name, is_income)) > MAX_TRANSACTION_DESCRIPTION:
                problems.append(f"{label} con una descripción de más de {MAX_TRANSACTION_DESCRIPTION} caracteres")

    if problems:
        return problems

    balances = calculate_balances(source)
    for uid, account in accounts.items():
        if uid in account_map and target(uid) == MOVE and balances[uid] != (account["balance"] or 0):
            name = account["title"] or account_map[uid]["nombre"]
            problems.append(f"Los movimientos de {name} no dan el saldo que guarda el backup")
    return problems


def calculate_balances(source):
    balances = Counter()
    for item in source["transactions"]:
        amount = item["amountInAccountCurrency"] or 0
        balances[item["accounts"][0]] += amount if item["type"] == "Income" else -amount
    for item in source["transfers"]:
        balances[item["origins"][0]] -= item["fromAmount"]
        balances[item["destinations"][0]] += item["fromAmount"]
    return balances


# --- Escritura ---


def to_amount(cents):
    """El mismo texto que escribe EF Core para un decimal: 1234.5, 20.0."""
    text = f"{Decimal(cents) / 100:.2f}"
    return text[:-1] if text.endswith("0") else text


def to_color(value):
    return f"#{value & 0xFFFFFF:06X}"


def to_timestamp(value):
    moment = datetime.fromisoformat(value.replace("Z", "+00:00"))
    return moment.astimezone(timezone.utc).strftime("%Y-%m-%d %H:%M:%S")


def insert(db, table, **values):
    columns = ", ".join(f'"{column}"' for column in values)
    marks = ", ".join("?" for _ in values)
    return db.execute(f'INSERT INTO "{table}" ({columns}) VALUES ({marks})', tuple(values.values())).lastrowid


def check_empty(db):
    filled = [
        table
        for table in ("Accounts", "Transactions", "Transfers", "CreditCards", "RecurringTransactions")
        if db.execute(f'SELECT COUNT(*) FROM "{table}"').fetchone()[0]
    ]
    if db.execute("SELECT COUNT(*) FROM Categories WHERE NOT IsDefault").fetchone()[0]:
        filled.append("Categories")
    if filled:
        raise MudanzaError([f"La base de destino ya tiene datos: {', '.join(filled)}"])
    defaults = dict(db.execute("SELECT IsIncome, Id FROM Categories WHERE IsDefault"))
    if defaults.keys() != {0, 1}:
        raise MudanzaError(["La base de destino no tiene las dos categorías Otros del sistema"])
    return defaults


def write(db, source, equivalences):
    """Copia todo y devuelve lo que tiene que haber quedado."""
    default_categories = check_empty(db)
    account_map, category_map = equivalences["cuentas"], equivalences["categorias"]

    account_ids = {}
    # La principal va primero.
    for uid, account in sorted(source["accounts"].items(), key=lambda pair: pair[0] != MAIN_ACCOUNT):
        if account_map.get(uid, {}).get("destino") != MOVE:
            continue
        account_ids[uid] = insert(
            db, "Accounts",
            Name=account_map[uid]["nombre"],
            CurrencyCode=account["currencyCode"],
            InitialBalance=to_amount(0),
            IncludeInBalanceGlobal=int(not account["ignoreInBalance"]),
            IsPrincipal=int(uid == MAIN_ACCOUNT),
            Icon_Code=account_map[uid]["icono"],
            Icon_ColorHex=to_color(account["color"]),
            CreatedAt=to_timestamp(account["created"]),
            LastModifiedAt=None,
            IsDeleted=0,
        )
    balances = calculate_balances(source)
    expected = {
        "balances": {account_ids[uid]: balances[uid] for uid in account_ids},
        "sources": Counter(),
        "totals": Counter(),
    }

    category_ids, next_position = {}, Counter()
    for uid, category in source["categories"].items():
        is_income = int(category["type"] == "Income")
        sort_order = next_position[is_income]
        next_position[is_income] += 1
        if category_map[uid]["destino"] == SYSTEM:
            category_ids[uid] = default_categories[is_income]
            db.execute("UPDATE Categories SET SortOrder = ? WHERE Id = ?", (sort_order, category_ids[uid]))
            continue
        category_ids[uid] = insert(
            db, "Categories",
            Name=category_map[uid]["nombre"],
            IsIncome=is_income,
            IsDefault=0,
            SortOrder=sort_order,
            Icon_Code=category_map[uid]["icono"],
            Icon_ColorHex=to_color(category["color"]),
            CreatedAt=to_timestamp(category["created"]),
            LastModifiedAt=None,
            IsDeleted=0,
        )

    closed_transfer_categories = {}

    def closed_transfer_category(item, is_income):
        """La categoría de las transferencias con cuentas eliminadas. Se crea una por tipo, si hace falta."""
        if is_income not in closed_transfer_categories:
            category = equivalences["transferenciasConEliminadas"]
            closed_transfer_categories[is_income] = insert(
                db, "Categories",
                Name=category["nombre"],
                IsIncome=int(is_income),
                IsDefault=0,
                SortOrder=next_position[int(is_income)],
                Icon_Code=category["icono"],
                Icon_ColorHex=category["color"],
                CreatedAt=to_timestamp(item["created"]),
                LastModifiedAt=None,
                IsDeleted=0,
            )
        return closed_transfer_categories[is_income]

    def insert_transaction(item, account_id, cents, is_income, source_id, category_id=None, description=None):
        expected["sources"][source_id] += 1
        return insert(
            db, "Transactions",
            AccountId=account_id,
            Amount=to_amount(cents),
            CategoryId=category_id,
            CreatedAt=to_timestamp(item["created"]),
            Description=description,
            EffectiveDate=item["date"],
            IsDeleted=0,
            IsIncome=int(is_income),
            LastModifiedAt=None,
            TransactionSourceId=source_id,
        )

    started_accounts = set()
    for item in source["transactions"]:
        account_id = account_ids.get(item["accounts"][0])
        if account_id is None:
            continue
        is_first = account_id not in started_accounts
        started_accounts.add(account_id)
        cents, is_income = item["amountInAccountCurrency"], item["type"] == "Income"
        comment = (item["comment"] or "").strip() or None
        if item["categories"]:
            category_id = category_ids[item["categories"][0]]
            expected["totals"][category_id, item["date"][:4]] += cents
            insert_transaction(item, account_id, cents, is_income, MANUAL_ENTRY, category_id, comment)
        else:
            default = INITIAL_BALANCE_DESCRIPTION if is_first else ADJUSTMENT_DESCRIPTION
            insert_transaction(item, account_id, cents, is_income, SYSTEM_ADJUSTMENT, description=comment or default)

    for item in source["transfers"]:
        origin_id = account_ids.get(item["origins"][0])
        destination_id = account_ids.get(item["destinations"][0])
        if origin_id is None and destination_id is None:
            continue
        cents = item["fromAmount"]
        if origin_id is None or destination_id is None:
            is_income = origin_id is None
            closed_uid = item["origins" if is_income else "destinations"][0]
            category_id = closed_transfer_category(item, is_income)
            expected["totals"][category_id, item["date"][:4]] += cents
            insert_transaction(
                item, destination_id if is_income else origin_id, cents, is_income, MANUAL_ENTRY, category_id,
                closed_transfer_description(item, account_map[closed_uid]["nombre"], is_income))
            continue
        comment = (item["comment"] or "").strip() or None
        insert(
            db, "Transfers",
            OriginTransactionId=insert_transaction(item, origin_id, cents, False, TRANSFER, description=comment),
            DestinationTransactionId=insert_transaction(item, destination_id, cents, True, TRANSFER, description=comment),
            EffectiveDate=item["date"],
            Description=comment,
            CreatedAt=to_timestamp(item["created"]),
            LastModifiedAt=None,
            IsDeleted=0,
        )
    return expected


# --- Verificación ---


def verify(db, expected):
    """Lee la base armada y la compara con lo esperado."""
    cents = "CAST(ROUND(SUM({}) * 100) AS INTEGER)"
    balances = dict(db.execute(
        f"SELECT a.Id, COALESCE({cents.format('t.SignedAmount')}, 0) FROM Accounts a"
        " LEFT JOIN Transactions t ON t.AccountId = a.Id GROUP BY a.Id"))
    sources = dict(db.execute("SELECT TransactionSourceId, COUNT(*) FROM Transactions GROUP BY 1"))
    totals = {
        (category, year): total
        for category, year, total in db.execute(
            f"SELECT CategoryId, substr(EffectiveDate, 1, 4), {cents.format('Amount')}"
            " FROM Transactions WHERE CategoryId IS NOT NULL GROUP BY 1, 2")
    }
    transfers = db.execute("SELECT COUNT(*) FROM Transfers").fetchone()[0]

    problems = []
    if balances != expected["balances"]:
        problems.append("Los saldos no coinciden con los del backup")
    if sources != dict(expected["sources"]) or transfers * 2 != sources.get(TRANSFER, 0):
        problems.append("Las cantidades no coinciden con las del backup")
    if totals != dict(expected["totals"]):
        problems.append("Los totales por categoría y por año no coinciden con los del backup")
    if db.execute("PRAGMA foreign_key_check").fetchone():
        problems.append("Hay referencias rotas")
    if db.execute("PRAGMA integrity_check").fetchone()[0] != "ok":
        problems.append("La base no pasa integrity_check")
    if problems:
        raise MudanzaError(problems)


def summarize(db):
    lines = ["Cuentas:"]
    for name, currency, balance in db.execute(
        "SELECT a.Name, a.CurrencyCode, printf('%,.2f', TOTAL(t.SignedAmount)) FROM Accounts a"
        " LEFT JOIN Transactions t ON t.AccountId = a.Id GROUP BY a.Id ORDER BY a.Id"
    ):
        lines.append(f"  {name}: {currency} {balance}")
    counts = Counter(dict(db.execute("SELECT TransactionSourceId, COUNT(*) FROM Transactions GROUP BY 1")))
    categories = db.execute("SELECT COUNT(*) FROM Categories").fetchone()[0]
    first, last = db.execute("SELECT MIN(EffectiveDate), MAX(EffectiveDate) FROM Transactions").fetchone()
    lines += [
        f"Transacciones: {counts[MANUAL_ENTRY]}",
        f"Ajustes: {counts[SYSTEM_ADJUSTMENT]}",
        f"Transferencias: {counts[TRANSFER] // 2}",
        f"Categorías: {categories}",
        f"Fechas: {first} a {last}",
    ]
    return "\n".join(lines)


def mudar(backup_path, equivalences_path, target_path):
    if not Path(target_path).is_file():
        raise MudanzaError([f"No existe la base de destino: {target_path}"])
    equivalences = json.loads(Path(equivalences_path).read_text(encoding="utf-8"))
    source = read_backup(backup_path)
    problems = find_problems(source, equivalences)
    if problems:
        raise MudanzaError(problems)
    with closing(sqlite3.connect(target_path)) as db:
        db.execute("PRAGMA foreign_keys = ON")
        with db:  # Confirma todo junto o no deja nada.
            verify(db, write(db, source, equivalences))
        return summarize(db)


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    if len(sys.argv) != 4:
        sys.exit(__doc__)
    try:
        print(mudar(*sys.argv[1:]))
        print("LISTO: coincide con el backup")
    except MudanzaError as error:
        print(f"FRENÓ, no se escribió nada:\n{error}")
        sys.exit(1)


if __name__ == "__main__":
    main()
