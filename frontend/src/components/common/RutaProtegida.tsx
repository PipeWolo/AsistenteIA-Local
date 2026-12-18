import { Navigate } from 'react-router-dom';
import { useAuth } from '../../context/AuthContext';
import type { Rol } from '../../types';

interface Props {
  children: React.ReactNode;
  rolRequerido?: Rol;
}

export function RutaProtegida({ children, rolRequerido }: Props) {
  const { usuario } = useAuth();

  if (!usuario) {
    return <Navigate to="/login" replace />;
  }

  if (rolRequerido && usuario.rol !== rolRequerido) {
    return <Navigate to="/chat" replace />;
  }

  return <>{children}</>;
}