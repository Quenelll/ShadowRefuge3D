#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;

public class SoundGenerator3D
{
    [MenuItem("Tools/Згенерувати звуки для 3D")]
    public static void Generate3DSounds()
    {
        string folder = "Assets/Sounds3D";
        if (!Directory.Exists(folder))
            Directory.CreateDirectory(folder);

        // 1. Підбір руни (магічний передзвін)
        SaveWav(folder + "/Pickup.wav", 0.35f,
            t => t < 0.12f ? 523.25f : (t < 0.24f ? 659.25f : 1046.50f),
            t => (1f - t / 0.35f) * 0.35f, false);

        // 2. Шелест паперу записки
        SaveWav(folder + "/Paper.wav", 0.22f,
            t => 0f,
            t => Mathf.Sin((t / 0.22f) * Mathf.PI) * 0.25f, true);

        // 3. Нявкання кота Вакіча
        SaveWav(folder + "/CatMeow.wav", 0.45f,
            t => t < 0.18f ? Mathf.Lerp(420f, 680f, t / 0.18f) : Mathf.Lerp(680f, 360f, (t - 0.18f) / 0.27f),
            t => Mathf.Sin((t / 0.45f) * Mathf.PI) * 0.35f, false);

        // 4. Глухий стукіт зачиненої брами
        SaveWav(folder + "/DoorLocked.wav", 0.25f,
            t => Mathf.Lerp(130f, 45f, t / 0.25f),
            t => (1f - t / 0.25f) * 0.5f, false);

        // 5. Фанфари перемоги
        SaveWav(folder + "/Victory.wav", 0.75f,
            t => t < 0.18f ? 523.25f : (t < 0.36f ? 659.25f : (t < 0.54f ? 783.99f : 1046.50f)),
            t => (1f - (t / 0.75f) * 0.5f) * 0.4f, false);

        // 6. Замах кайлом (свист повітря)
        SaveWav(folder + "/Swing.wav", 0.18f,
            t => Mathf.Lerp(320f, 120f, t / 0.18f),
            t => Mathf.Sin((t / 0.18f) * Mathf.PI) * 0.28f, true);

        // 7. Удар по ворогу
        SaveWav(folder + "/Hit.wav", 0.20f,
            t => Mathf.Lerp(210f, 60f, t / 0.20f),
            t => (1f - t / 0.20f) * 0.55f, false);

        // 8. Ламання залізної решітки
        SaveWav(folder + "/GrateBreak.wav", 0.42f,
            t => Mathf.Lerp(420f, 85f, t / 0.42f),
            t => (1f - t / 0.42f) * 0.5f, true);

        // 9. Ковток зілля
        SaveWav(folder + "/Potion.wav", 0.32f,
            t => t < 0.16f ? Mathf.Lerp(350f, 700f, t / 0.16f) : Mathf.Lerp(500f, 920f, (t - 0.16f) / 0.16f),
            t => Mathf.Sin((t / 0.32f) * Mathf.PI) * 0.32f, false);

        AssetDatabase.Refresh();
        Debug.Log("Готово! 9 звуків збережено у папку Assets/Sounds3D");
    }

    private static void SaveWav(string path, float duration, System.Func<float, float> freqFunc, System.Func<float, float> ampFunc, bool isNoise)
    {
        int sampleRate = 44100;
        int samples = Mathf.FloorToInt(sampleRate * duration);
        System.Random rng = new System.Random(42);

        using (FileStream fs = new FileStream(path, FileMode.Create))
        using (BinaryWriter writer = new BinaryWriter(fs))
        {
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + samples * 2);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(sampleRate);
            writer.Write(sampleRate * 2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            writer.Write(samples * 2);

            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float raw;
                if (isNoise)
                {
                    raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                }
                else
                {
                    phase += 2f * Mathf.PI * freqFunc(t) / sampleRate;
                    raw = Mathf.Sin(phase);
                }
                float sample = Mathf.Clamp(raw * ampFunc(t), -1f, 1f);
                writer.Write((short)(sample * short.MaxValue));
            }
        }
    }
}
#endif
