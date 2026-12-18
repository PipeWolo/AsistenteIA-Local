import { useEffect, useState } from 'react';
import { departamentosApi } from '../../api/departamentosApi';
import type { Departamento } from '../../types';

export function DepartamentosList() {
  const [departamentos, setDepartamentos] = useState<Departamento[]>([]);
  const [nombre, setNombre] = useState('');
  const [descripcion, setDescripcion] = useState('');
  const [editandoId, setEditandoId] = useState<number | null>(null);
  const [error, setError] = useState<string | null>(null);

  const cargar = async () => {
    const data = await departamentosApi.listar(true); // incluye inactivos para el admin
    setDepartamentos(data);
  };

  useEffect(() => {
    cargar();
  }, []);

  const limpiarFormulario = () => {
    setNombre('');
    setDescripcion('');
    setEditandoId(null);
    setError(null);
  };

  const handleGuardar = async () => {
    if (!nombre.trim()) {
      setError('El nombre es obligatorio.');
      return;
    }

    try {
      if (editandoId) {
        await departamentosApi.actualizar(editandoId, { nombre, descripcion: descripcion || null, activo: true });
      } else {
        await departamentosApi.crear({ nombre, descripcion: descripcion || null });
      }
      limpiarFormulario();
      await cargar();
    } catch (err: unknown) {
      const mensaje =
        err && typeof err === 'object' && 'response' in err
          ? (err as { response?: { data?: { mensaje?: string } } }).response?.data?.mensaje
          : undefined;
      setError(mensaje || 'Error al guardar el departamento.');
    }
  };

  const handleEditar = (d: Departamento) => {
    setEditandoId(d.id);
    setNombre(d.nombre);
    setDescripcion(d.descripcion || '');
    setError(null);
  };

  const handleToggleActivo = async (d: Departamento) => {
    await departamentosApi.actualizar(d.id, { nombre: d.nombre, descripcion: d.descripcion, activo: !d.activo });
    await cargar();
  };

  return (
    <div>
      <div className="upload-card">
        <h3>{editandoId ? 'Editar departamento' : 'Nuevo departamento'}</h3>
        <div className="upload-form">
          <input type="text" placeholder="Nombre" value={nombre} onChange={(e) => setNombre(e.target.value)} />
          <input type="text" placeholder="Descripción (opcional)" value={descripcion} onChange={(e) => setDescripcion(e.target.value)} />
          <button onClick={handleGuardar}>{editandoId ? 'Guardar cambios' : 'Crear'}</button>
          {editandoId && <button onClick={limpiarFormulario} className="btn-secundario">Cancelar</button>}
        </div>
        {error && <p className="error-text">{error}</p>}
      </div>

      <table className="admin-table">
        <thead>
          <tr>
            <th>Nombre</th>
            <th>Descripción</th>
            <th>Estado</th>
            <th></th>
          </tr>
        </thead>
        <tbody>
          {departamentos.map((d) => (
            <tr key={d.id}>
              <td>{d.nombre}</td>
              <td>{d.descripcion || '-'}</td>
              <td>
                <span className="badge" style={{ backgroundColor: d.activo ? '#16a34a' : '#999' }}>
                  {d.activo ? 'Activo' : 'Inactivo'}
                </span>
              </td>
              <td>
                <button onClick={() => handleEditar(d)}>Editar</button>
                <button onClick={() => handleToggleActivo(d)} className="btn-secundario">
                  {d.activo ? 'Desactivar' : 'Activar'}
                </button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}