namespace Match3.Core
{
    /// <summary>Спецфишки.</summary>
    public enum Special
    {
        None = 0,
        /// <summary>Ракета, сносит ряд.</summary>
        RocketRow,
        /// <summary>Ракета, сносит столбец.</summary>
        RocketColumn,
        Bomb,
        /// <summary>Радужный шар, убирает целый цвет.</summary>
        Rainbow,
        /// <summary>Стрекоза, сама летит к цели.</summary>
        Dragonfly
    }

    /// <summary>То, что занимает клетку целиком и ломается ударами.</summary>
    public enum Obstacle
    {
        None = 0,
        Crate,
        Pot,
        Bramble
    }

    public enum GoalKind
    {
        /// <summary>Собрать фишки цвета <see cref="Goal.Color"/>.</summary>
        Color = 0,
        Crate,
        Moss,
        Ice,
        Pot,
        Bramble
    }

    public sealed class Goal
    {
        public readonly GoalKind Kind;
        /// <summary>Цвет фишки для целей вида Color, иначе -1.</summary>
        public readonly int Color;
        public int Left;

        public Goal(GoalKind kind, int color, int left) { Kind = kind; Color = color; Left = left; }

        public bool Done => Left <= 0;
    }

    /// <summary>Фишка на поле. Id не меняется, пока фишка жива: по нему экран находит её картинку.</summary>
    public sealed class Tile
    {
        public readonly int Id;
        /// <summary>Цвет 0…5; у спецфишек -1.</summary>
        public int Color;
        public Special Special;

        public Tile(int id, int color) { Id = id; Color = color; }

        public void MakeSpecial(Special special) { Special = special; Color = -1; }
    }
}
