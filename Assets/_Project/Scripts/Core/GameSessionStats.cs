namespace ExtincionInversa.Core
{
    public static class GameSessionStats
    {
        public static float RestorationLevel;
        public static int EnemiesPurified;
        public static int AnimalsRescued;
        public static int TotalAnimals;
        public static float BiodiversityIndex;

        public static void Reset()
        {
            RestorationLevel = 0f;
            EnemiesPurified = 0;
            AnimalsRescued = 0;
            TotalAnimals = 0;
            BiodiversityIndex = 0f;
        }
    }
}