import axiosClient from './axiosClient';
import type { Departamento } from '../types';

export const departamentosApi = {
  listar: async (incluirInactivos = false): Promise<Departamento[]> => {
    const { data } = await axiosClient.get<Departamento[]>('/Departamentos', { params: { incluirInactivos } });
    return data;
  },

  crear: async (payload: { nombre: string; descripcion: string | null }): Promise<Departamento> => {
    const { data } = await axiosClient.post<Departamento>('/Departamentos', payload);
    return data;
  },

  actualizar: async (id: number, payload: { nombre: string; descripcion: string | null; activo: boolean }) => {
    await axiosClient.put(`/Departamentos/${id}`, payload);
  },

  eliminar: async (id: number) => {
    await axiosClient.delete(`/Departamentos/${id}`);
  },
};