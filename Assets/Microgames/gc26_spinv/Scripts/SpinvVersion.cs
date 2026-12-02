namespace GC26.Spinv
{
    // Номер версии игры. Своя константа, а не Application.version: ProjectSettings общие для группы и их не трогаем
    public static class SpinvVersion
    {
        public const string Number = "1.0.0";
        public static string Label => "v" + Number;
    }
}
