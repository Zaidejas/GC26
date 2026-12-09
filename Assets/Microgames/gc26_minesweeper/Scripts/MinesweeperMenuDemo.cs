using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GC26.Minesweeper
{
    // A small looping gameplay animation under the menu buttons, on a 6×4 demo board:
    //   1. a "finger" taps a cell and an empty area opens (with its numbers)
    //   2. it long-presses a hidden cell: a yellow ring fills, a yellow flag appears
    //   3. it taps a cell next to the area: a number opens
    //   4. a second yellow flag, a short pause, then the board resets and it starts again
    // Runs on unscaled time, only while the menu's first page is shown. Decoration only: it doesn't catch taps.
    public class MinesweeperMenuDemo : MonoBehaviour
    {
        const int W = 6, H = 4;          // demo board size
        const float Cell = 104f;         // cell size in canvas units

        // Red flags at (4,0), (5,2) and (4,3) (x right, y down); the numbers are worked out from them.
        static readonly Vector2Int[] MinePositions = { new Vector2Int(4, 0), new Vector2Int(5, 2), new Vector2Int(4, 3) };
        static readonly Vector2Int FirstTap = new Vector2Int(1, 2);      // opens columns 0–3
        static readonly Vector2Int Flag1 = new Vector2Int(4, 0);
        static readonly Vector2Int Number = new Vector2Int(4, 1);        // shows "2"
        static readonly Vector2Int Flag2 = new Vector2Int(4, 3);

        MinesweeperSprites sprites;
        readonly bool[,] mines = new bool[W, H];
        readonly int[,] numbers = new int[W, H];
        Image[,] tiles, icons;
        Text[,] labels;
        RectTransform board, pointer;
        Image ring;

        /// <summary>Changes every time a cell opens or gets a flag (the self-test checks it moves).</summary>
        public int Changes { get; private set; }

        public void Init(MinesweeperSprites s, Font font, Color yellow)
        {
            sprites = s;
            foreach (var m in MinePositions) mines[m.x, m.y] = true;
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                    foreach (var n in Around(x, y))
                        if (mines[n.x, n.y]) numbers[x, y]++;

            var root = (RectTransform)transform;
            gameObject.AddComponent<LayoutElement>().preferredHeight = H * Cell + 24f;

            board = NewRect("DemoBoard", root);
            board.anchorMin = board.anchorMax = board.pivot = new Vector2(0.5f, 0.5f);
            board.sizeDelta = new Vector2(W * Cell, H * Cell);

            tiles = new Image[W, H];
            icons = new Image[W, H];
            labels = new Text[W, H];
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                {
                    RectTransform c = NewRect($"Cell {x},{y}", board);
                    c.anchorMin = c.anchorMax = new Vector2(0.5f, 0.5f);
                    c.sizeDelta = new Vector2(Cell - 4f, Cell - 4f);
                    c.anchoredPosition = CellCenter(x, y);
                    tiles[x, y] = c.gameObject.AddComponent<Image>();
                    tiles[x, y].type = Image.Type.Sliced;
                    tiles[x, y].raycastTarget = false;

                    RectTransform i = NewRect("Icon", c);
                    i.anchorMin = new Vector2(0.14f, 0.14f);
                    i.anchorMax = new Vector2(0.86f, 0.86f);
                    i.offsetMin = i.offsetMax = Vector2.zero;
                    icons[x, y] = i.gameObject.AddComponent<Image>();
                    icons[x, y].preserveAspect = true;
                    icons[x, y].raycastTarget = false;

                    RectTransform t = NewRect("Number", c);
                    t.anchorMin = Vector2.zero;
                    t.anchorMax = Vector2.one;
                    t.offsetMin = t.offsetMax = Vector2.zero;
                    labels[x, y] = t.gameObject.AddComponent<Text>();
                    labels[x, y].font = font;
                    labels[x, y].fontSize = 62;
                    labels[x, y].fontStyle = FontStyle.Bold;
                    labels[x, y].alignment = TextAnchor.MiddleCenter;
                    labels[x, y].raycastTarget = false;
                }

            pointer = NewRect("Finger", board);
            pointer.anchorMin = pointer.anchorMax = new Vector2(0.5f, 0.5f);
            pointer.sizeDelta = new Vector2(60, 60);
            var dot = pointer.gameObject.AddComponent<Image>();
            dot.sprite = sprites.Dot;
            dot.color = new Color(1f, 1f, 1f, 0.85f);
            dot.raycastTarget = false;
            pointer.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(3, -3);

            RectTransform r = NewRect("Ring", pointer);
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(100, 100);
            ring = r.gameObject.AddComponent<Image>();
            ring.sprite = sprites.Ring;
            ring.color = yellow;
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillAmount = 0f;
            ring.raycastTarget = false;

            ResetBoard();
            // OnEnable already ran when the component was added (before this Init), so start here if visible.
            if (isActiveAndEnabled) StartCoroutine(Loop());
        }

        void OnEnable()
        {
            if (tiles != null) StartCoroutine(Loop());
        }

        void OnDisable() => StopAllCoroutines();

        IEnumerator Loop()
        {
            while (true)
            {
                ResetBoard();
                yield return Wait(0.6f);
                pointer.anchoredPosition = CellCenter(FirstTap.x, FirstTap.y) + new Vector2(-40, -150);
                pointer.gameObject.SetActive(true);

                yield return Move(CellCenter(FirstTap.x, FirstTap.y), 0.5f);   // 1. tap: an area opens
                yield return Tap();
                yield return OpenArea(FirstTap);
                yield return Wait(0.4f);

                yield return Move(CellCenter(Flag1.x, Flag1.y), 0.5f);         // 2. long press: yellow flag
                yield return LongPress(Flag1);
                yield return Wait(0.3f);

                yield return Move(CellCenter(Number.x, Number.y), 0.4f);       // 3. tap: a number
                yield return Tap();
                OpenCell(Number);
                yield return Wait(0.3f);

                yield return Move(CellCenter(Flag2.x, Flag2.y), 0.5f);         // 4. another yellow flag
                yield return LongPress(Flag2);
                pointer.gameObject.SetActive(false);
                yield return Wait(1.6f);
            }
        }

        // ---- helpers

        void ResetBoard()
        {
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                {
                    tiles[x, y].sprite = sprites.HiddenTile;
                    icons[x, y].enabled = false;
                    labels[x, y].text = "";
                }
            pointer.gameObject.SetActive(false);
            pointer.localScale = Vector3.one;
            ring.fillAmount = 0f;
        }

        IEnumerator OpenArea(Vector2Int start)
        {
            var order = new List<Vector2Int>();
            var seen = new bool[W, H];
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            seen[start.x, start.y] = true;
            while (queue.Count > 0)
            {
                Vector2Int p = queue.Dequeue();
                order.Add(p);
                if (numbers[p.x, p.y] != 0) continue;
                foreach (var n in Around(p.x, p.y))
                    if (!seen[n.x, n.y] && !mines[n.x, n.y]) { seen[n.x, n.y] = true; queue.Enqueue(n); }
            }
            foreach (var p in order)
            {
                OpenCell(p);
                yield return Wait(0.05f);
            }
        }

        void OpenCell(Vector2Int p)
        {
            tiles[p.x, p.y].sprite = sprites.OpenTile;
            if (numbers[p.x, p.y] > 0)
            {
                labels[p.x, p.y].text = numbers[p.x, p.y].ToString();
                labels[p.x, p.y].color = MinesweeperCellView.NumberColors[numbers[p.x, p.y] - 1];
            }
            Changes++;
        }

        IEnumerator LongPress(Vector2Int c)
        {
            for (float t = 0; t < 0.7f; t += Time.unscaledDeltaTime)
            {
                ring.fillAmount = t / 0.7f;
                yield return null;
            }
            ring.fillAmount = 0f;
            icons[c.x, c.y].sprite = sprites.YellowFlag;
            icons[c.x, c.y].enabled = true;
            Changes++;
        }

        IEnumerator Move(Vector2 to, float seconds)
        {
            Vector2 from = pointer.anchoredPosition;
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            {
                pointer.anchoredPosition = Vector2.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            pointer.anchoredPosition = to;
        }

        IEnumerator Tap()
        {
            for (float t = 0; t < 0.22f; t += Time.unscaledDeltaTime)
            {
                float s = 1f - 0.35f * Mathf.Sin(Mathf.PI * t / 0.22f);
                pointer.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            pointer.localScale = Vector3.one;
        }

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime) yield return null;
        }

        static IEnumerable<Vector2Int> Around(int x, int y)
        {
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    int nx = x + dx, ny = y + dy;
                    if ((dx != 0 || dy != 0) && nx >= 0 && ny >= 0 && nx < W && ny < H) yield return new Vector2Int(nx, ny);
                }
        }

        static Vector2 CellCenter(int x, int y) =>
            new Vector2((x + 0.5f) * Cell - W * Cell / 2f, H * Cell / 2f - (y + 0.5f) * Cell);

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }
    }
}
