using System.Collections.Generic;

namespace Match3.Core
{
    // Правила считают ход целиком и сразу, а сюда по порядку записывают, что произошло.
    // Экран проигрывает эти шаги один за другим и сам решает, сколько каждый длится.
    // Время delay дано в миллисекундах от начала шага.

    public abstract class Step { }

    /// <summary>Две фишки поменялись местами. Back: совпадения не вышло, и они вернулись.</summary>
    public sealed class SwapStep : Step { public int A, B; public bool Back; }

    /// <summary>Волна совпадений номер Combo (с нуля) началась; Center: клетка первой фишки или -1.</summary>
    public sealed class ComboStep : Step { public int Combo; public int Center; }

    /// <summary>Удар по клеткам и эффекты спецфишек.</summary>
    public sealed class BlastStep : Step
    {
        public readonly List<Hit> Hits = new List<Hit>();
        public readonly List<Effect> Effects = new List<Effect>();
        public int Length;
    }

    public enum HitKind { Tile, Obstacle, Ice, Moss }

    public struct Hit
    {
        public HitKind Kind;
        public int Cell;
        public int Delay;
        /// <summary>Убранная фишка (для Tile).</summary>
        public int TileId;
        public int Color;
        public Special Special;
        public Obstacle Obstacle;
        /// <summary>Сколько слоёв или ударов осталось.</summary>
        public int Left;
        /// <summary>Номер цели, которой это засчиталось, или -1.</summary>
        public int Goal;
        public int GoalLeft;
    }

    public enum EffectKind { RocketRow, RocketColumn, Bomb, Dragonfly, Bolts, RainbowPair }

    public struct Effect
    {
        public EffectKind Kind;
        public int Cell;
        public int Delay;
        /// <summary>Размер взрыва бомбы.</summary>
        public int Size;
        /// <summary>Для Bolts: цвет и клетки, куда бьют лучи.</summary>
        public int Color;
        public List<int> Targets;
    }

    /// <summary>Стрекозы летят к целям; Load: что стрекоза несёт и взорвёт на месте.</summary>
    public sealed class FlightStep : Step { public readonly List<Flight> Flights = new List<Flight>(); }

    public struct Flight { public int From, To; public Special Load; }

    /// <summary>Фишки стали спецфишками. Born: фишка появилась заново в пустой клетке.</summary>
    public sealed class SpecialStep : Step { public readonly List<NewSpecial> Items = new List<NewSpecial>(); }

    public struct NewSpecial { public int Cell; public int TileId; public Special Special; public bool Born; }

    /// <summary>Фишки падают. Точки пути идут по тактам от 0 до Ticks.</summary>
    public sealed class FallStep : Step { public int Ticks; public readonly List<Fall> Falls = new List<Fall>(); }

    public sealed class Fall
    {
        public int TileId;
        public int Color;
        public bool Born;
        public readonly List<FallPoint> Points = new List<FallPoint>();
    }

    public struct FallPoint { public int Tick, Row, Column; }

    /// <summary>Колючка разрослась в клетку Cell и съела фишку.</summary>
    public sealed class SpreadStep : Step { public int Cell; public int TileId; public int Goal; public int GoalLeft; }

    /// <summary>Поле перемешано. NoMoves: потому что ходов не осталось.</summary>
    public sealed class ShuffleStep : Step { public bool NoMoves; public readonly List<Recolored> Tiles = new List<Recolored>(); }

    public struct Recolored { public int TileId; public int Color; public Special Special; }

    /// <summary>Победный салют: оставшийся ход превратил фишку в спецфишку.</summary>
    public sealed class BonusMoveStep : Step { public int Cell; public int TileId; public Special Special; public int MovesLeft; }
}
