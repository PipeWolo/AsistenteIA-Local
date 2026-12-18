import { useEffect, useState, useCallback } from 'react';
import { documentosApi } from '../../api/documentosApi';
import { departamentosApi } from '../../api/departamentosApi';
import type { Documento, Departamento } from '../../types';
import React from 'react';

const ESTADO_COLOR: Record<string, string> = {
  Procesando: '#f59e0b',
  Listo: '#16a34a',
  Error: '#dc2626',
};

export function DocumentosPanel() {
  const [documentos, setDocumentos] = useState<Documento[]>([]);
  const [departamentos, setDepartamentos] = useState<Departamento[]>([]);
  const [archivoSeleccionado, setArchivoSeleccionado] = useState<File | null>(null);
  const [departamentoDestino, setDepartamentoDestino] = useState<number | ''>('');
  const [subiendo, setSubiendo] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const ESTADO_COLOR: Record<string, string> = {
    Procesando: '#f59e0b',
    PendienteRevision: '#8b5cf6',
    Listo: '#16a34a',
    Error: '#dc2626',
    Rechazado: '#6b7280',
    };

    const CALIDAD_ICONO: Record<string, string> = {
    Buena: '🟢',
    Regular: '🟡',
    Mala: '🔴',
    };

  const cargarDatos = useCallback(async () => {
    const [docs, deptos] = await Promise.all([documentosApi.listar(), departamentosApi.listar()]);
    setDocumentos(docs);
    setDepartamentos(deptos);
  }, []);

  useEffect(() => {
    cargarDatos();
  }, [cargarDatos]);

  // Polling simple: mientras haya documentos "Procesando", refrescamos cada 3 segundos
  useEffect(() => {
    const hayPendientes = documentos.some((d) => d.estado === 'Procesando');
    if (!hayPendientes) return;

    const intervalo = setInterval(cargarDatos, 3000);
    return () => clearInterval(intervalo);
  }, [documentos, cargarDatos]);

  const handleSubir = async () => {
    if (!archivoSeleccionado || !departamentoDestino) {
      setError('Seleccioná un archivo y un departamento.');
      return;
    }

    setError(null);
    setSubiendo(true);
    try {
      await documentosApi.subir(archivoSeleccionado, departamentoDestino);
      setArchivoSeleccionado(null);
      setDepartamentoDestino('');
      await cargarDatos();
    } catch (err: unknown) {
      const mensaje =
        err && typeof err === 'object' && 'response' in err
          ? (err as { response?: { data?: { mensaje?: string } } }).response?.data?.mensaje
          : undefined;
      setError(mensaje || 'Error al subir el documento.');
    } finally {
      setSubiendo(false);
    }
  };

  const handleEliminar = async (id: number) => {
    if (!confirm('¿Eliminar este documento? Esta acción no se puede deshacer.')) return;
    await documentosApi.eliminar(id);
    await cargarDatos();
  };

  const formatearTamanio = (bytes: number) => {
    if (bytes < 1024) return `${bytes} B`;
    if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
    return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
  };

  const handleAprobar = async (id: number) => {
    await documentosApi.aprobar(id);
    await cargarDatos();
    };

    const handleRechazar = async (id: number) => {
    if (!confirm('¿Rechazar este documento? No estará disponible para el chat.')) return;
    await documentosApi.rechazar(id);
    await cargarDatos();
    };

    const handleUsarNombreSugerido = async (doc: Documento) => {
    if (!doc.nombreSugerido) return;
    await documentosApi.renombrar(doc.id, doc.nombreSugerido);
    await cargarDatos();
    };
  
  return (
    <div>
      <div className="upload-card">
        <h3>Subir nuevo documento</h3>
        <div className="upload-form">
          <input
            type="file"
            accept=".pdf,.docx,.xlsx"
            onChange={(e) => setArchivoSeleccionado(e.target.files?.[0] ?? null)}
          />
          <select
            value={departamentoDestino}
            onChange={(e) => setDepartamentoDestino(e.target.value ? Number(e.target.value) : '')}
          >
            <option value="">Seleccionar departamento...</option>
            {departamentos.map((d) => (
              <option key={d.id} value={d.id}>{d.nombre}</option>
            ))}
          </select>
          <button onClick={handleSubir} disabled={subiendo}>
            {subiendo ? 'Subiendo...' : 'Subir documento'}
          </button>
        </div>
        {error && <p className="error-text">{error}</p>}
        <p className="upload-hint">Formatos permitidos: PDF, Word (.docx), Excel (.xlsx)</p>
      </div>

      <table className="admin-table">
        <thead>
            <tr>
                <th>Nombre</th>
                <th>Departamento</th>
                <th>Tipo</th>
                <th>Tamaño</th>
                <th>Estado</th>
                <th>Calidad</th>
                <th>Chunks</th>
                <th>Fecha</th>
                <th></th>
            </tr>
        </thead>
<tbody>
  {documentos.map((doc) => (
    <React.Fragment key={doc.id}>
      <tr>
        <td>{doc.nombreOriginal}</td>
        <td>{doc.departamentoNombre}</td>
        <td>{doc.tipoArchivo}</td>
        <td>{formatearTamanio(doc.tamanioBytes)}</td>

        <td>
          <span
            className="badge"
            style={{ backgroundColor: ESTADO_COLOR[doc.estado] }}
          >
            {doc.estado === 'PendienteRevision'
              ? 'Pendiente de revisión'
              : doc.estado}
          </span>
        </td>

        <td>
          {doc.calidadDetectada
            ? `${CALIDAD_ICONO[doc.calidadDetectada]} ${doc.calidadDetectada}`
            : '-'}
        </td>

        <td>{doc.cantidadChunks || '-'}</td>
        <td>{new Date(doc.fechaSubida).toLocaleDateString()}</td>

        <td>
          {doc.estado === 'PendienteRevision' && (
            <>
              <button
                onClick={() => handleAprobar(doc.id)}
                style={{ backgroundColor: '#16a34a' }}
              >
                Aprobar
              </button>

              <button
                onClick={() => handleRechazar(doc.id)}
                className="btn-eliminar"
              >
                Rechazar
              </button>
            </>
          )}

          <button
            className="btn-eliminar"
            onClick={() => handleEliminar(doc.id)}
          >
            Eliminar
          </button>
        </td>
      </tr>

      {doc.estado === 'PendienteRevision' &&
        (doc.resumenGenerado || doc.advertencias.length > 0) && (
          <tr>
            <td
              colSpan={9}
              style={{
                background: '#faf9ff',
                fontSize: '0.85rem',
                padding: '0.8rem 1rem',
              }}
            >
              {doc.resumenGenerado && (
                <p>
                  <strong>Resumen:</strong> {doc.resumenGenerado}
                </p>
              )}

              {doc.advertencias.length > 0 && (
                <p style={{ color: '#b45309' }}>
                  <strong>⚠️ Advertencias:</strong>{' '}
                  {doc.advertencias.join(' · ')}
                </p>
              )}

              {doc.nombreSugerido && (
                <p>
                  <strong>Nombre sugerido:</strong> {doc.nombreSugerido}{' '}
                  <button
                    onClick={() => handleUsarNombreSugerido(doc)}
                    style={{ fontSize: '0.75rem' }}
                  >
                    Usar este nombre
                  </button>
                </p>
              )}
            </td>
          </tr>
        )}
    </React.Fragment>
  ))}
</tbody>
      </table>
    </div>
  );
}