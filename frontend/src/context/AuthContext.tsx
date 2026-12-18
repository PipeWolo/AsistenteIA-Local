import { createContext, useContext, useState, type ReactNode } from 'react';
import { authApi } from '../api/authApi';
import type { Rol } from '../types';

interface SesionUsuario {
  nombre: string;
  rol: Rol;
  departamentosIds: number[];
}

interface AuthContextType {
  usuario: SesionUsuario | null;
  login: (email: string, password: string) => Promise<void>;
  logout: () => void;
  cargando: boolean;
}

const AuthContext = createContext<AuthContextType | undefined>(undefined);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [usuario, setUsuario] = useState<SesionUsuario | null>(() => {
    const guardado = localStorage.getItem('usuario');
    return guardado ? JSON.parse(guardado) : null;
  });
  const [cargando, setCargando] = useState(false);

  const login = async (email: string, password: string) => {
    setCargando(true);
    try {
      const respuesta = await authApi.login(email, password);
      const sesion: SesionUsuario = {
        nombre: respuesta.nombre,
        rol: respuesta.rol,
        departamentosIds: respuesta.departamentosIds,
      };

      localStorage.setItem('token', respuesta.token);
      localStorage.setItem('usuario', JSON.stringify(sesion));
      setUsuario(sesion);
    } finally {
      setCargando(false);
    }
  };

  const logout = () => {
    localStorage.removeItem('token');
    localStorage.removeItem('usuario');
    setUsuario(null);
  };

  return (
    <AuthContext.Provider value={{ usuario, login, logout, cargando }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const context = useContext(AuthContext);
  if (!context) throw new Error('useAuth debe usarse dentro de un AuthProvider');
  return context;
}