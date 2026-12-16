namespace GC26.Bomber
{
    // Language of the texts the simulation produces (toasts, floating texts, status line). See BomberLoc.
    public sealed partial class BomberWorld
    {
        public BomberLang Lang = BomberLang.Ru;

        /// <summary>Translates a Russian text into the current language.</summary>
        public string T(string ru) => BomberLoc.Tr(Lang, ru);

        /// <summary>Translates a Russian template ("Скрап: {0}") and fills it in.</summary>
        public string F(string ru, params object[] args) => string.Format(T(ru), args);
    }
}
