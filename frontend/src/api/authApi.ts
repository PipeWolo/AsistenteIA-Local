import axiosClient from './axiosClient';
import type { LoginResponse, Usuario } from '../types';

export const authApi = {
  login: async (email: string, password: string): Promise<LoginResponse> => {
    const { data } = await axiosClient.post<LoginResponse>('/Auth/login', { email, password });
    return data;
  },

  crearUsuario: async (payload: { nombre: string; email: string; password: string; rol: string; departamentosIds: number[] }) => {
    const { data } = await axiosClient.post('/Auth/usuarios', payload);
    return data;
  },

  listarUsuarios: async (incluirInactivos = false): Promise<Usuario[]> => {
    const { data } = await axiosClient.get<Usuario[]>('/Auth/usuarios', { params: { incluirInactivos } });
    return data;
  },

  actualizarUsuario: async (id: number, payload: { nombre: string; rol: string; activo: boolean; departamentosIds: number[] }) => {
    await axiosClient.put(`/Auth/usuarios/${id}`, payload);
  },

  desactivarUsuario: async (id: number) => {
    await axiosClient.delete(`/Auth/usuarios/${id}`);
  },
};