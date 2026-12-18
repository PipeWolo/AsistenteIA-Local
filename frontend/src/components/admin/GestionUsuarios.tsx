import { useEffect, useState } from 'react';
import { authApi } from '../../api/authApi';
import { departamentosApi } from '../../api/departamentosApi';
import type { Usuario, Departamento, Rol } from '../../types';

export function GestionUsuarios() {
  const [usuarios, setUsuarios] = useState<Usuario[]>([]);
  const [departamentos, setDepartamentos] = useState<Departamento[]>([]);
  const [mostrarFormulario, setMostrarFormulario] = useState(false);
  const [editandoId, setEditandoId] = useState<number | null>(null);

  const [nombre, setNombre] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [rol, setRol] = useState<Rol>('Usuario');
  const [deptosSeleccionados, setDeptosSeleccionados] = useState<number[]>([]);
  const [error, setError] = useState<string | null>(null);

  const cargar = async () => {
    const [usrs, deptos] = await Promise.all([authApi.listarUsuarios(true), departamentosApi.listar()]);
    setUsuarios(usrs);
    setDepartamentos(deptos);
  };

  useEffect(() => {
    cargar();
  }, []);

  const limpiarFormulario = () => {
    setNombre('');
    setEmail('');
    setPassword('');
    setRol('Usuario');
    setDeptosSeleccionados([]);
    setEditandoId(null);
    setMostrarFormulario(false);
    setError(null);
  };

  const toggleDepartamento = (id: number) => {
    setDeptosSeleccionados((prev) =>
      prev.includes(id) ? prev.filter((d) => d !== id) : [...prev, id]
    );
  };

  const handleGuardar = async () => {
    if (!nombre.trim() || (!editandoId && (!email.trim() || !password.trim()))) {
      setError('Completá los campos obligatorios.');
      return;
    }

    try {
      if (editandoId) {
        await authApi.actualizarUsuario(editandoId, {
          nombre,
          rol,
          activo: true,
          departamentosIds: deptosSeleccionados,
        });
      } else {
        await authApi.crearUsuario({ nombre, email, password, rol, departamentosIds: deptosSeleccionados });
      }
      limpiarFormulario();
      await cargar();
    } catch (err: unknown) {
      const mensaje =
        err && typeof err === 'object' && 'response' in err
          ? (err as { response?: { data?: { mensaje?: string } } }).response?.data?.mensaje
          : undefined;
      setError(mensaje || 'Error al guardar el usuario.');
    }
  };

  const handleEditar = (u: Usuario) => {
    setEditandoId(u.id);
    setNombre(u.nombre);
    setEmail(u.email);
    setRol(u.rol);
    setDeptosSeleccionados(u.departamentos.map((d) => d.id));
    setMostrarFormulario(true);
    setError(null);
  };

  const handleToggleActivo = async (u: Usuario) => {
    await authApi.actualizarUsuario(u.id, {
      nombre: u.nombre,
      rol: u.rol,
      activo: !u.activo,
      departamentosIds: u.departamentos.map((d) => d.id),
    });
    await cargar();
  };

  return (
    <div>
      {!mostrarFormulario ? (
        <button className="btn-nueva-conversacion" style={{ width: 'auto', marginBottom: '1rem' }} onClick={() => setMostrarFormulario(true)}>
          + Nuevo usuario
        </button>
      ) : (
        <div className="upload-card">
          <h3>{editandoId ? 'Editar usuario' : 'Nuevo usuario'}</h3>
          <div className="upload-form" style={{ flexDirection: 'column', alignItems: 'stretch' }}>
            <input type="text" placeholder="Nombre" value={nombre} onChange={(e) => setNombre(e.target.value)} />
            <input
              type="email"
              placeholder="Email"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              disabled={!!editandoId}
            />
            {!editandoId && (
              <input type="password" placeholder="Contraseña" value={password} onChange={(e) => setPassword(e.target.value)} />
            )}
            <select value={rol} onChange={(e) => setRol(e.target.value as Rol)}>
              <option value="Usuario">Usuario</option>
              <option value="Admin">Admin</option>
            </select>

            <div>
              <p style={{ fontSize: '0.85rem', color: '#666', marginBottom: '0.4rem' }}>Departamentos con acceso:</p>
              <div className="checkbox-group">
                {departamentos.map((d) => (
                  <label key={d.id} className="checkbox-item">
                    <input
                      type="checkbox"
                      checked={deptosSeleccionados.includes(d.id)}
                      onChange={() => toggleDepartamento(d.id)}
                    />
                    {d.nombre}
                  </label>
                ))}
              </div>
            </div>

            <div style={{ display: 'flex', gap: '0.5rem' }}>
              <button onClick={handleGuardar}>{editandoId ? 'Guardar cambios' : 'Crear usuario'}</button>
              <button onClick={limpiarFormulario} className="btn-secundario">Cancelar</button>
            </div>
          </div>
          {error && <p className="error-text">{error}</p>}
        </div>
      )}

      <table className="admin-table">
        <thead>
          <tr>
            <th>Nombre</th>
            <th>Email</th>
            <th>Rol</th>
            <th>Departamentos</th>
            <th>Estado</th>
            <th></th>
          </tr>
        </thead>
        <tbody>
          {usuarios.map((u) => (
            <tr key={u.id}>
              <td>{u.nombre}</td>
              <td>{u.email}</td>
              <td>{u.rol}</td>
              <td>{u.departamentos.map((d) => d.nombre).join(', ') || '-'}</td>
              <td>
                <span className="badge" style={{ backgroundColor: u.activo ? '#16a34a' : '#999' }}>
                  {u.activo ? 'Activo' : 'Inactivo'}
                </span>
              </td>
              <td>
                <button onClick={() => handleEditar(u)}>Editar</button>
                <button onClick={() => handleToggleActivo(u)} className="btn-secundario">
                  {u.activo ? 'Desactivar' : 'Activar'}
                </button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}