/**
 * Aviso de Reportes cuando una consulta falla, en el lugar de lo que no se pudo cargar. A diferencia de
 * ErrorAlert, se ve con cualquier error y permite reintentar.
 */

import { useQueryClient } from "@tanstack/react-query";
import { OctagonXIcon } from "lucide-react";
import type { ApiError } from "@/api/types";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";

interface ReportLoadErrorProps {
  error: ApiError;
}

export function ReportLoadError({ error }: ReportLoadErrorProps) {
  const queryClient = useQueryClient();

  // Reintenta todo lo que falló en la pantalla: cuando se corta la red fallan varias consultas juntas
  const handleRetry = () => {
    queryClient.refetchQueries({
      type: "active",
      predicate: (query) => query.state.status === "error",
    });
  };

  return (
    <Alert variant="destructive">
      <OctagonXIcon />
      <AlertTitle>No se pudieron cargar los datos</AlertTitle>
      <AlertDescription>
        <p>{error.message}</p>
        {error.errors?.map(({ message }) => (
          <p key={message}>{message}</p>
        ))}
        <Button type="button" variant="outline" size="sm" className="mt-2" onClick={handleRetry}>
          Reintentar
        </Button>
      </AlertDescription>
    </Alert>
  );
}
