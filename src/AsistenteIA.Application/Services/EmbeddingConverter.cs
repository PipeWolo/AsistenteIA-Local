using System;
using System.Collections.Generic;
using System.Text;

namespace AsistenteIA.Application.Services;

public static class EmbeddingConverter
{
    public static byte[] AByte(float[] vector)
    {
        var bytes = new byte[vector.Length * sizeof(float)];
        Buffer.BlockCopy(vector, 0, bytes, 0, bytes.Length);
        return bytes;
    }

    public static float[] AFloatArray(byte[] bytes)
    {
        var vector = new float[bytes.Length / sizeof(float)];
        Buffer.BlockCopy(bytes, 0, vector, 0, bytes.Length);
        return vector;
    }

    public static float SimilitudCoseno(float[] a, float[] b)
    {
        if (a.Length != b.Length)
            throw new InvalidOperationException("Los vectores deben tener la misma dimensión.");

        float productoPunto = 0, normaA = 0, normaB = 0;

        for (int i = 0; i < a.Length; i++)
        {
            productoPunto += a[i] * b[i];
            normaA += a[i] * a[i];
            normaB += b[i] * b[i];
        }

        if (normaA == 0 || normaB == 0) return 0;

        return productoPunto / (MathF.Sqrt(normaA) * MathF.Sqrt(normaB));
    }
}