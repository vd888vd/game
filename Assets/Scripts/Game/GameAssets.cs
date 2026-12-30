using System;
using System.Collections.Generic;
using UnityEngine;

namespace Match3.Game
{
    /// <summary>Картинка и её размеры в единицах интерфейса (экран 390 × 844).</summary>
    [Serializable]
    public sealed class Art
    {
        public string name;
        public Sprite sprite;
        public Vector2 size;
        /// <summary>Поля вокруг картинки под тень и обводку: слева, сверху, справа, снизу.</summary>
        public Vector4 pad;
        /// <summary>Место левого верхнего угла на рисунке сада (для предметов сада).</summary>
        public Vector2 at;
        /// <summary>Картинка растягивается с сохранением углов.</summary>
        public bool sliced;
    }

    /// <summary>Путь бабочки: точки через равные промежутки, x и y подряд.</summary>
    [Serializable]
    public sealed class FlyPath
    {
        public float seconds;
        public float[] points;
    }

    /// <summary>
    /// Всё, что игра загружает: рисунки, звуки, шрифты, уровни. Файл Assets/Settings/GameAssets.asset собирает
    /// скрипт tools/make-unity-assets.py; картинку можно заменить и прямо в инспекторе.
    /// </summary>
    [CreateAssetMenu(menuName = "Три в ряд/Ресурсы игры", fileName = "GameAssets")]
    public sealed class GameAssets : ScriptableObject
    {
        public Art[] art;
        public AudioClip[] sounds;
        public Font medium;
        public Font bold;
        public Font extraBold;
        public Font black;
        public TextAsset levels;
        public FlyPath[] flies;

        private Dictionary<string, Art> artByName;
        private Dictionary<string, AudioClip> soundByName;

        public Art Find(string id)
        {
            if (artByName == null)
            {
                artByName = new Dictionary<string, Art>();
                foreach (var a in art) artByName[a.name] = a;
            }
            if (!artByName.TryGetValue(id, out var found)) throw new KeyNotFoundException("Нет картинки «" + id + "» в GameAssets");
            return found;
        }

        public AudioClip Sound(string id)
        {
            if (soundByName == null)
            {
                soundByName = new Dictionary<string, AudioClip>();
                foreach (var s in sounds) if (s != null) soundByName[s.name] = s;
            }
            return soundByName.TryGetValue(id, out var clip) ? clip : null;
        }
    }
}
