import type { Fuente, FuenteSql } from '../../types';

interface Props {
  fuentes: Fuente[];
  fuenteSql?: FuenteSql | null;
}

export function SourceCitation({ fuentes, fuenteSql }: Props) {
  if (fuenteSql) {
    return (
      <div className="source-citation">
        <span className="source-citation__label">Fuente:</span>
        <span className="source-citation__chip" title={fuenteSql.sqlEjecutado}>
          📊 {fuenteSql.fuenteDeDatosNombre}
        </span>
      </div>
    );
  }

  if (fuentes.length === 0) return null;

  return (
    <div className="source-citation">
      <span className="source-citation__label">Fuentes:</span>
      {fuentes.map((f) => (
        <span key={f.documentoId} className="source-citation__chip" title={`Relevancia: ${(f.similitud * 100).toFixed(0)}%`}>
          📄 {f.documentoNombre}
        </span>
      ))}
    </div>
  );
}