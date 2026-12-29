/**
 * Mensaje de Reportes cuando no hay nada para mostrar.
 */

interface ReportMessageProps {
  title: string;
  description: string;
  /** Qué puede hacer el usuario para seguir */
  action?: React.ReactNode;
}

export function ReportMessage({ title, description, action }: ReportMessageProps) {
  return (
    <div className="glass-card rounded-2xl p-8 text-center">
      <h2 className="text-lg font-semibold text-foreground">{title}</h2>
      <p className="mt-2 text-sm text-muted-foreground">{description}</p>
      {action && <div className="mt-6">{action}</div>}
    </div>
  );
}
