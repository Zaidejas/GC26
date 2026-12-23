namespace GC26._2048Classic
{
    /// <summary>
    /// Women's history facts: one per tile value 2..2048, shown under the board for the biggest tile so far
    /// (<see cref="FactPanel2048"/>), and the Apollo fact in the win window of the first level.
    /// Each in English and in Russian (<see cref="Lang2048"/>). TextMeshPro rich text; the Cyrillic comes from the font's dynamic fallback.
    /// </summary>
    public static class Facts2048
    {
        /// <summary>The values that have a fact, ascending.</summary>
        public static readonly int[] Values = { 2, 4, 8, 16, 32, 64, 128, 256, 512, 1024, 2048 };

        /// <summary>The value whose fact belongs to <paramref name="maxTile"/>: the biggest one not above it, 0 if none.</summary>
        public static int ValueFor(int maxTile)
        {
            int best = 0;
            foreach (int v in Values)
                if (v <= maxTile) best = v;
            return best;
        }

        /// <summary>The fact of <paramref name="value"/> in the current language (<see cref="Lang2048"/>), null if it has none.</summary>
        public static string TextFor(int value) => Lang2048.Russian ? RuFact(value) : EnFact(value);

        static string RuFact(int value) => value switch
        {
            2 => Fact(2, "Две организации, одна цель",
                "В 1869 году в США появились две организации, боровшиеся за право женщин голосовать: National Woman Suffrage Association и American Woman Suffrage Association. Они выбрали разные пути, но стремились к одному. В 1890 году организации объединились, доказав, что общая цель может оказаться сильнее разногласий."),

            4 => Fact(4, "Четыре направления борьбы",
                "Женщины боролись не только за право голоса. Они требовали доступа к образованию, права владеть собственностью, равных возможностей в профессии и права самостоятельно распоряжаться своей жизнью. Борьба за равенство всегда была больше, чем борьба за один закон."),

            8 => Fact(8, "8 марта 1917 года",
                "Женщины Петрограда вышли на улицы с требованиями хлеба, мира и перемен. Протест работниц текстильных фабрик стал одним из событий, положивших начало Февральской революции. Так женский протест вошёл в историю как часть большого политического перелома."),

            16 => Fact(16, "В шестнадцать лет она уже меняла историю",
                "В 1912 году 16-летняя Мейбл Пин-Хуа Ли возглавила демонстрацию за избирательные права женщин в Нью-Йорке. Она ехала верхом впереди марша, привлекая внимание к борьбе за равенство. Позже Мейбл стала учёной и продолжила выступать за образование женщин."),

            32 => Fact(32, "Амелия Эрхарт: небо не имеет границ",
                "В 1932 году Амелия Эрхарт стала первой женщиной, самостоятельно и без остановок пересёкшей Атлантический океан на самолёте. Её полёт продолжался почти 15 часов. Она доказала, что авиация не должна быть исключительно мужской территорией."),

            64 => Fact(64, "Шестьдесят четыре года перемен",
                "В 1848 году в Сенека-Фолс состоялась историческая конференция за права женщин. Спустя 64 года Мейбл Пин-Хуа Ли участвовала в масштабном марше суфражисток в Нью-Йорке. За это время женское движение выросло от первых собраний до массовых демонстраций."),

            128 => Fact(128, "От первых требований к мировому движению",
                "В 1848 году женщины собрались в Сенека-Фолс, чтобы заявить о своих правах. Через 128 лет, в 1976 году, ООН начала Десятилетие женщин, посвящённое равенству, развитию и миру. Борьба, начавшаяся с отдельных собраний, стала международной повесткой."),

            256 => Fact(256, "Женщины занимают своё место в политике",
                "В 2018 году в США 256 женщин выиграли партийные праймериз и получили возможность бороться за места в Конгрессе. Годом ранее британская Лейбористская партия выдвинула 256 женщин-кандидаток на парламентских выборах. Два разных государства, одна общая перемена: женщины всё активнее участвуют в принятии политических решений."),

            512 => Fact(512, "Женская партия за мир",
                "В 1915 году в США появилась Women's Peace Party, одной из основательниц которой была Джейн Аддамс. За первый год организация выросла до 512 участниц и 33 местных отделений. Женщины объединились, чтобы выступить против войны и отстаивать мирное решение международных конфликтов."),

            1024 => Fact(1024, "Цена права быть услышанными",
                "В Великобритании борьба суфражисток сопровождалась арестами, заключениями и голодовками. Согласно архивному списку за 1906–1914 годы, за деятельность в поддержку женского избирательного права были заключены 1224 женщины и 109 мужчин. Многие женщины продолжали протестовать даже за тюремными стенами."),

            2048 => Fact(2048, "История ещё не закончена",
                "Женщины получили право голосовать, открыли двери университетов, изменили науку, искусство, медицину и политику. Но равенство не стало завершённой историей. Каждое новое поколение продолжает эту борьбу, создавая возможности для тех, кто придёт после него."),

            _ => null,
        };

        static string EnFact(int value) => value switch
        {
            2 => Fact(2, "Two Organizations, One Goal",
                "In 1869, two major organizations fighting for women's right to vote were founded in the United States: the National Woman Suffrage Association and the American Woman Suffrage Association. They followed different strategies but shared the same goal. In 1890, they joined forces, proving that a common purpose could overcome disagreements."),

            4 => Fact(4, "Four Areas of the Fight for Women's Rights",
                "Women fought for more than just the right to vote. They demanded access to education, the right to own property, equal professional opportunities, and the freedom to make decisions about their own lives. The struggle for equality was always about more than a single law."),

            8 => Fact(8, "March 8, 1917",
                "Women in Petrograd took to the streets demanding bread, peace, and change. Protests led by textile workers became one of the events that helped spark the February Revolution. Their protest became part of a major political turning point in Russian history."),

            16 => Fact(16, "She Was Already Changing History at Sixteen",
                "In 1912, sixteen-year-old Mabel Ping-Hua Lee took part in a major women's suffrage parade in New York City, riding on horseback at the front of the procession. She was a Chinese-American activist who fought for women's voting rights and better educational opportunities. She later became a scholar and continued advocating for women's education."),

            32 => Fact(32, "Amelia Earhart: The Sky Has No Limits",
                "In 1932, Amelia Earhart became the first woman to fly solo and nonstop across the Atlantic Ocean. Her journey lasted almost 15 hours. She proved that aviation did not have to be a world reserved for men."),

            64 => Fact(64, "Sixty-Four Years of Change",
                "In 1848, the Seneca Falls Convention became one of the first major organized gatherings for women's rights in the United States. Sixty-four years later, Mabel Ping-Hua Lee participated in a major suffrage parade in New York. During those years, the women's movement grew from early meetings into large public demonstrations."),

            128 => Fact(128, "From Early Demands to a Global Movement",
                "In 1848, women gathered at Seneca Falls to demand equal rights. Exactly 128 years later, in 1976, the United Nations launched the Decade for Women, focusing on equality, development, and peace. What began with local gatherings had become an international movement."),

            256 => Fact(256, "Women Take Their Place in Politics",
                "In 2018, 256 women in the United States won their party primaries and advanced to compete for seats in Congress. A year earlier, the British Labour Party nominated 256 women candidates in the general election. Two different countries, one shared change: women were becoming increasingly involved in political decision-making."),

            512 => Fact(512, "The Women's Peace Party",
                "In 1915, the Women's Peace Party was founded in the United States, with social reformer Jane Addams among its founders. During its first year, the organization grew to 512 members and established 33 local branches. These women united to oppose war and promote peaceful solutions to international conflicts."),

            1024 => Fact(1024, "The Price of Being Heard",
                "In Britain, the suffragettes faced arrests, imprisonment, and hunger strikes. According to an archival list covering 1906–1914, 1,224 women and 109 men were imprisoned for activities supporting women's right to vote. Many women continued protesting even behind prison walls."),

            2048 => Fact(2048, "The Story Is Not Over",
                "Women won the right to vote, opened the doors of universities, and transformed science, art, medicine, and politics. But equality is not a finished story. Every new generation continues the struggle, creating opportunities for those who will come after them."),

            _ => null,
        };

        /// <summary>The first level (4×4) is passed: shown in the win window, in the current language.</summary>
        public static string Hamilton => Lang2048.Russian ? HamiltonRu : HamiltonEn;

        const string HamiltonEn =
            "<b>Margaret Hamilton and the 512 words of Apollo's memory</b>\n" +
            "The magic of small code in space: Margaret Hamilton led the development of the on-board software " +
            "for NASA's Apollo program and coined the very term \"software engineering\". " +
            "The Apollo Guidance Computer (AGC) that landed on the Moon had a tiny working memory of only 2048 words " +
            "(its critical blocks and task buffers were measured in chunks of 512 words). The error-handling design " +
            "that Hamilton's team built within these tight memory limits saved the Apollo 11 landing in 1969 " +
            "from being aborted when the computer was overloaded.";

        const string HamiltonRu =
            "<b>Маргарет Гамильтон и 512 слов оперативной памяти «Аполлона»</b>\n" +
            "Магия малого кода в космосе: Маргарет Гамильтон руководила разработкой бортового программного обеспечения " +
            "для космической программы NASA «Аполлон» и ввела в обиход сам термин «программная инженерия» (software engineering). " +
            "Бортовой компьютер высадки на Луну (AGC) располагал крошечным объёмом оперативной памяти — всего 2048 слов " +
            "(из которых критические блоки и буферы задач измерялись квантами по 512 слов). Именно архитектура обработки ошибок, " +
            "созданная командой Гамильтон в условиях жёстких ограничений памяти, спасла посадку «Аполлона-11» в 1969 году " +
            "от срыва из-за перегрузки компьютера.";

        // The value itself is not in the text: the panel shows it as a tile next to the text.
        static string Fact(int value, string title, string body) => "<b>" + title + "</b>\n" + body;
    }
}
