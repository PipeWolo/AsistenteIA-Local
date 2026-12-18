import axiosClient from './axiosClient';
import type { Documento } from '../types';

export const documentosApi = {
  listar: async (): Promise<Documento[]> => {
    const { data } = await axiosClient.get<Documento[]>('/Documentos');
    return data;
  },

  subir: async (archivo: File, departamentoId: number): Promise<Documento> => {
    const formData = new FormData();
    formData.append('archivo', archivo);
    formData.append('departamentoId', departamentoId.toString());

    const { data } = await axiosClient.post<Documento>('/Documentos', formData, {
      headers: { 'Content-Type': 'multipart/form-data' },
    });
    return data;
  },

  eliminar: async (id: number) => {
    await axiosClient.delete(`/Documentos/${id}`);
  },

  aprobar: async (id: number) => {
    await axiosClient.post(`/Documentos/${id}/aprobar`);
  },
  rechazar: async (id: number) => {
    await axiosClient.post(`/Documentos/${id}/rechazar`);
  },
  renombrar: async (id: number, nuevoNombre: string) => {
    await axiosClient.put(`/Documentos/${id}/renombrar`, { nuevoNombre });
  },
};