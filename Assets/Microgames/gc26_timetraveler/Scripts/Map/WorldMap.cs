using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GC26.Timetraveler
{
    /// <summary>
    /// The "open world": a top-down map the traveler walks around freely. Each timeline is a region
    /// stacked upwards; level nodes sit on a path. Stand on a node to see its panel and press Play.
    /// Locked timelines are behind a gate. Walk: drag/hold a finger (or the mouse) where to go, or WASD / arrows.
    /// The map is bigger than the screen: the camera follows the traveler both ways and stops at the map edges.
    /// Shops and mini-games open the same way; NPC spots are placeholders ("coming soon") for the diary.
    /// Art slots: map_ground, map_path, map_gate (tiled), map_node, map_node_done, map_node_locked, map_player,
    /// map_npc, map_shop, map_minigame.
    /// </summary>
    public class WorldMap : MonoBehaviour
    {
        const float WalkSpeed = 9f;
        const float NodeSize = 2f;
        const float NodeReach = 1.6f;
        const float PlaceSize = 1.6f;
        const float MapBottom = -6f;
        const float CameraSmoothTime = 0.15f;
        const float LookAbove = 3f;      // the camera looks a little ahead (up the map)

        static readonly Color GroundPlayable = new Color(0.30f, 0.42f, 0.24f);
        static readonly Color GroundLocked = new Color(0.25f, 0.25f, 0.28f);
        static readonly Color PathColor = new Color(0.62f, 0.52f, 0.36f);
        static readonly Color NodeOpen = new Color(0.95f, 0.95f, 0.95f);
        static readonly Color NodeDone = new Color(1f, 0.82f, 0.25f);
        static readonly Color NodeLocked = new Color(0.45f, 0.45f, 0.5f);
        static readonly Color NodeEndless = new Color(0.7f, 0.45f, 0.95f);
        static readonly Color GateColor = new Color(0.55f, 0.2f, 0.2f);
        static readonly Color Background = new Color(0.08f, 0.1f, 0.08f);
        static readonly Color NpcColor = new Color(0.35f, 0.85f, 0.8f);
        static readonly Color ShopColor = new Color(0.85f, 0.6f, 0.3f);
        static readonly Color MinigameColor = new Color(0.95f, 0.5f, 0.75f);

        public event Action<Vector2> PositionChanged;

        Camera _camera;
        TimetravelerSave _save;
        Action<TimetravelerLevel> _playLevel;
        Action _playEndless, _back;
        Action<TimetravelerPlace> _openPlace;
        RunnerShapes _shapes;
        Transform _player;
        SpriteRenderer _playerRenderer;
        Sprite[] _walkFrames;             // the runner's run cycle, played slower while walking (null = still picture)
        float _walkPhase;
        const float WalkFramesPerUnit = 1.6f;
        Vector2? _walkTarget;
        float _maxY;
        float _viewTop;                 // highest world y the camera may show
        Vector3 _cameraVelocity;
        TimetravelerPlace _nearPlace;

        TimetravelerLevel _nearLevel;
        bool _nearEndless;
        Rect _panelRect, _menuButtonRect;   // GUI coordinates: pointer presses there do not walk
        GUIStyle _label, _title, _button, _nodeLabel;
        readonly TimetravelerUi _ui = new TimetravelerUi();

        public void Init(Camera cam, TimetravelerSave save, Vector2? start, Action<TimetravelerLevel> playLevel,
            Action playEndless, Action<TimetravelerPlace> openPlace, Action back)
        {
            _camera = cam;
            _save = save;
            _playLevel = playLevel;
            _playEndless = playEndless;
            _openPlace = openPlace;
            _back = back;
            _shapes = new RunnerShapes();
            _camera.orthographic = true;
            _camera.orthographicSize = RunnerCamera.CanvasHeightPx / RunnerCamera.PixelsPerUnit / 2f;
            _camera.backgroundColor = Background;

            BuildRegions();
            BuildLevels();
            BuildPlaces();
            BuildTrees();
            BuildPlayer(start ?? DefaultStart());
            MoveCamera(snap: true);
        }

        // ---------- building ----------

        void BuildRegions()
        {
            var w = TimetravelerLevels.MapHalfWidth;
            var lastPlayableTop = 0f;
            for (_shapes.Era = 0; _shapes.Era < TimetravelerLevels.Eras.Length; _shapes.Era++)
            {
                var era = TimetravelerLevels.Eras[_shapes.Era];
                var bottom = era.MapBottom == 0f ? MapBottom : era.MapBottom;   // a bit of land below the first node
                var height = era.MapBottom + TimetravelerLevels.EraHeight - bottom;
                if (era.IsOpen(_save))
                {
                    _shapes.Box(transform, "MapGround", -w, bottom, w * 2f, height, GroundPlayable, sortingOrder: -10,
                        slot: TimetravelerArt.MapGround, tile: true);
                    lastPlayableTop = era.MapBottom + TimetravelerLevels.EraHeight;
                }
                else
                {
                    // Locked timelines: the same ground art, darkened.
                    _shapes.Box(transform, "MapGroundLocked", -w, bottom, w * 2f, height, GroundLocked, sortingOrder: -10,
                        slot: TimetravelerArt.MapGround, tile: true, tint: true);
                }
            }
            _shapes.Era = 0;
            // A gate where the playable part ends; the traveler cannot walk past it.
            _shapes.Box(transform, "MapGate", -w, lastPlayableTop - 1f, w * 2f, 1f, GateColor, sortingOrder: -5,
                slot: TimetravelerArt.MapGate, tile: true);
            _maxY = lastPlayableTop - 2.5f;
            _viewTop = lastPlayableTop + 10f;   // peek at the locked timeline above the gate
        }

        void BuildPlaces()
        {
            foreach (var place in TimetravelerLevels.Places)
            {
                var (color, slot) = place.Kind == PlaceKind.Shop ? (ShopColor, TimetravelerArt.MapShop)
                    : place.Kind == PlaceKind.Minigame ? (MinigameColor, TimetravelerArt.MapMinigame)
                    : (NpcColor, TimetravelerArt.MapNpc);
                _shapes.Box(transform, "MapPlace_" + place.Name, place.MapPosition.x - PlaceSize / 2f,
                    place.MapPosition.y - PlaceSize / 2f, PlaceSize, PlaceSize, color, sortingOrder: -2, slot: slot);
            }
        }

        void BuildLevels()
        {
            var levels = TimetravelerLevels.All;
            var previous = new Vector2(levels[0].MapPosition.x, -4f);
            foreach (var level in levels)
            {
                Path(previous, level.MapPosition);
                previous = level.MapPosition;
                if (level == TimetravelerLevels.Era1[TimetravelerLevels.Era1.Length - 1])
                    Path(level.MapPosition, TimetravelerLevels.EndlessMapPosition);   // endless branches off after 1-5
                var state = _save.IsDone(level) ? NodeDone : _save.IsOpen(level) ? NodeOpen : NodeLocked;
                var slot = _save.IsDone(level) ? TimetravelerArt.MapNodeDone
                    : _save.IsOpen(level) ? TimetravelerArt.MapNode : TimetravelerArt.MapNodeLocked;
                Node("MapNode_" + level.Title, level.MapPosition, state, slot);
            }
            _shapes.Era = 0;
            Node("MapNode_Endless", TimetravelerLevels.EndlessMapPosition, _save.EndlessOpen ? NodeEndless : NodeLocked,
                _save.EndlessOpen ? TimetravelerArt.MapNodeEndless : TimetravelerArt.MapNodeLocked);
        }

        void Node(string name, Vector2 center, Color color, string slot)
        {
            _shapes.Box(transform, name, center.x - NodeSize / 2f, center.y - NodeSize / 2f, NodeSize, NodeSize, color,
                sortingOrder: -2, slot: slot);
        }

        /// <summary>An L-shaped path: across, then up.</summary>
        void Path(Vector2 from, Vector2 to)
        {
            const float width = 0.8f;
            var minX = Mathf.Min(from.x, to.x);
            _shapes.Era = EraAt(from.y) == 1 || EraAt(to.y) == 1 ? 1 : 0;   // the dark path wherever it touches sand
            _paths.Add((from, new Vector2(to.x, from.y)));
            _paths.Add((new Vector2(to.x, from.y), to));
            _shapes.Box(transform, "MapPath", minX - width / 2f, from.y - width / 2f, Mathf.Abs(to.x - from.x) + width, width,
                PathColor, sortingOrder: -8, slot: TimetravelerArt.MapPath, tile: true);
            var minY = Mathf.Min(from.y, to.y);
            _shapes.Box(transform, "MapPath", to.x - width / 2f, minY - width / 2f, width, Mathf.Abs(to.y - from.y) + width,
                PathColor, sortingOrder: -8, slot: TimetravelerArt.MapPath, tile: true);
        }

        static int EraAt(float y) => Mathf.Clamp(Mathf.FloorToInt(y / TimetravelerLevels.EraHeight), 0, TimetravelerLevels.Eras.Length - 1);

        readonly List<(Vector2 a, Vector2 b)> _paths = new List<(Vector2, Vector2)>();

        /// <summary>A forest of each timeline's trees, clear of paths, levels and places (looks only).</summary>
        void BuildTrees()
        {
            var rng = new System.Random(5);
            var edge = TimetravelerLevels.MapHalfWidth - 1f;
            for (var y = MapBottom + 1f; y < _viewTop; y += 2.7f)
                for (var x = -edge; x < edge; x += 3.1f)
                {
                    var at = new Vector2(x + (float)rng.NextDouble() * 2f, y + (float)rng.NextDouble() * 1.6f);
                    if (rng.NextDouble() < 0.35 || Mathf.Abs(at.y - _maxY - 2f) < 2.5f || !IsFree(at)) continue;
                    _shapes.Era = EraAt(at.y);
                    var tree = _shapes.Picture(transform, TimetravelerArt.MapTree, at.x, at.y, -3);
                    if (tree == null) { _shapes.Era = 0; return; }
                    tree.transform.position += new Vector3(0f, 0f, at.y * 0.001f);   // lower on the screen = in front
                    if (!TimetravelerLevels.Eras[_shapes.Era].IsOpen(_save)) tree.color = GroundLocked;
                }
            _shapes.Era = 0;
        }

        bool IsFree(Vector2 at)
        {
            foreach (var place in TimetravelerLevels.Places)
                if (Mathf.Abs(place.MapPosition.x - at.x) < 3.4f && at.y - place.MapPosition.y < 3f && place.MapPosition.y - at.y < 5f) return false;
            foreach (var (a, b) in _paths)
            {
                var d = b - a;
                var t = d.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(at - a, d) / d.sqrMagnitude) : 0f;
                var near = a + d * t;
                // A tree reaches up from its foot: more room below a path than above it.
                if (Mathf.Abs(near.x - at.x) < 2.4f && at.y - near.y < 1.2f && near.y - at.y < 3.8f) return false;
            }
            return true;
        }

        void BuildPlayer(Vector2 position)
        {
            var go = new GameObject("MapPlayer");
            go.transform.SetParent(transform, false);
            go.transform.position = position;
            _player = go.transform;
            _playerRenderer = go.AddComponent<SpriteRenderer>();
            _playerRenderer.sharedMaterial = _shapes.Material;
            _playerRenderer.sortingOrder = 5;
            // map_player slot, else the runner's traveler frame, else a plain box.
            var still = TimetravelerArt.Sprite(TimetravelerArt.MapPlayer);
            _walkFrames = still == null ? TravelerAnimator.LoadRunFrames() : null;
            _playerRenderer.sprite = still ?? (_walkFrames != null ? _walkFrames[0] : TravelerAnimator.LoadPreviewFrame());
            if (_playerRenderer.sprite == null)
            {
                Destroy(go);
                var box = _shapes.Box(transform, "MapPlayer", position.x - 0.75f, position.y, 1.5f, 2.2f,
                    RunnerWorldState.PastColor, sortingOrder: 5);
                Destroy(box.GetComponent<Collider2D>());
                var holder = new GameObject("MapPlayer");
                holder.transform.SetParent(transform, false);
                holder.transform.position = position;
                box.transform.SetParent(holder.transform, true);
                _player = holder.transform;
                _playerRenderer = null;
            }
            else TravelerAnimator.AddLight(_player, _shapes.Material, 4);
        }

        Vector2 DefaultStart()
        {
            foreach (var level in TimetravelerLevels.All)
                if (!_save.IsDone(level)) return level.MapPosition;
            return TimetravelerLevels.EndlessMapPosition;
        }

        // ---------- walking ----------

        void Update()
        {
            _ui.Update();
            var move = Vector2.zero;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
                if (kb.escapeKey.wasPressedThisFrame) { _back?.Invoke(); return; }
                if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) { PlayNear(); return; }
            }

            var pointer = Pointer.current;
            if (pointer != null && pointer.press.isPressed)
            {
                var screen = pointer.position.ReadValue();
                var gui = new Vector2(screen.x, Screen.height - screen.y);
                if (!_panelRect.Contains(gui) && !_menuButtonRect.Contains(gui))
                {
                    var world = _camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -_camera.transform.position.z));
                    _walkTarget = world;
                }
            }

            Vector2 pos = _player.position;
            if (move != Vector2.zero)
            {
                _walkTarget = null;
                pos += move.normalized * WalkSpeed * Time.deltaTime;
            }
            else if (_walkTarget.HasValue)
            {
                var to = _walkTarget.Value - pos;
                var step = WalkSpeed * Time.deltaTime;
                if (to.magnitude <= step) { pos = _walkTarget.Value; _walkTarget = null; }
                else pos += to.normalized * step;
                move = to;
            }
            if (_playerRenderer != null && Mathf.Abs(move.x) > 0.01f) _playerRenderer.flipX = move.x < 0f;

            var edge = TimetravelerLevels.MapHalfWidth - 1.2f;
            pos.x = Mathf.Clamp(pos.x, -edge, edge);
            pos.y = Mathf.Clamp(pos.y, MapBottom + 2f, _maxY);
            AnimateWalk(Vector2.Distance(_player.position, pos));
            if ((Vector2)_player.position != pos)
            {
                _player.position = pos;
                PositionChanged?.Invoke(pos);
            }

            FindNearNode(pos);
        }

        /// <summary>Walking plays the run cycle by distance; standing still shows the first frame.</summary>
        void AnimateWalk(float moved)
        {
            if (_walkFrames == null || _playerRenderer == null) return;
            if (moved < 0.0001f)
            {
                _walkPhase = 0f;
                _playerRenderer.sprite = _walkFrames[0];
                return;
            }
            _walkPhase = Mathf.Repeat(_walkPhase + moved * WalkFramesPerUnit, _walkFrames.Length);
            _playerRenderer.sprite = _walkFrames[Mathf.Clamp((int)_walkPhase, 0, _walkFrames.Length - 1)];
        }

        void LateUpdate() => MoveCamera(snap: false);

        /// <summary>Follows the traveler in x and y, smoothly, never showing past the map edges.</summary>
        void MoveCamera(bool snap)
        {
            if (_player == null) return;
            var halfH = _camera.orthographicSize;
            var halfW = halfH * _camera.aspect;
            var mapHalf = TimetravelerLevels.MapHalfWidth;

            var target = new Vector3(_player.position.x, _player.position.y + LookAbove, _camera.transform.position.z);
            target.x = halfW >= mapHalf ? 0f : Mathf.Clamp(target.x, -mapHalf + halfW, mapHalf - halfW);
            target.y = Mathf.Clamp(target.y, MapBottom + halfH, Mathf.Max(MapBottom + halfH, _viewTop - halfH));

            if (snap)
            {
                _camera.transform.position = target;
                _cameraVelocity = Vector3.zero;
            }
            else
            {
                _camera.transform.position = Vector3.SmoothDamp(_camera.transform.position, target, ref _cameraVelocity,
                    CameraSmoothTime, Mathf.Infinity, Time.unscaledDeltaTime);
            }
        }

        void FindNearNode(Vector2 pos)
        {
            _nearLevel = null;
            _nearEndless = false;
            _nearPlace = null;
            foreach (var level in TimetravelerLevels.All)
                if (Vector2.Distance(pos, level.MapPosition) < NodeReach) _nearLevel = level;
            if (_nearLevel == null && Vector2.Distance(pos, TimetravelerLevels.EndlessMapPosition) < NodeReach) _nearEndless = true;
            if (_nearLevel == null && !_nearEndless)
                foreach (var place in TimetravelerLevels.Places)
                    if (Vector2.Distance(pos, place.MapPosition) < NodeReach) _nearPlace = place;
        }

        void PlayNear()
        {
            if (_nearLevel != null && _save.IsOpen(_nearLevel)) _playLevel?.Invoke(_nearLevel);
            else if (_nearEndless && _save.EndlessOpen) _playEndless?.Invoke();
            else if (_nearPlace != null && _nearPlace.Kind != PlaceKind.Npc) _openPlace?.Invoke(_nearPlace);
        }

        // ---------- greybox UI ----------

        void OnGUI()
        {
            var unit = Screen.height / 40f;
            if (_label == null)
            {
                _label = new GUIStyle(TimetravelerUi.Label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
                _nodeLabel = new GUIStyle(TimetravelerUi.Label) { alignment = TextAnchor.MiddleCenter };
                _title = new GUIStyle(TimetravelerUi.Label) { alignment = TextAnchor.MiddleCenter };
                _button = TimetravelerUi.ButtonStyle();
            }
            _label.fontSize = Mathf.RoundToInt(unit * 0.8f);
            _nodeLabel.fontSize = Mathf.RoundToInt(unit * 0.9f);
            _title.fontSize = Mathf.RoundToInt(unit * 1.2f);
            _button.fontSize = Mathf.RoundToInt(unit * 0.9f);

            // Node and region labels, placed over the world.
            foreach (var level in TimetravelerLevels.All) WorldLabel(level.MapPosition - new Vector2(0f, 1.6f), level.Title, unit);
            WorldLabel(TimetravelerLevels.EndlessMapPosition - new Vector2(0f, 1.6f), "Endless", unit);
            foreach (var place in TimetravelerLevels.Places)
                WorldLabel(place.MapPosition + new Vector2(0f, 1.6f), place.Name, unit, _label);
            foreach (var era in TimetravelerLevels.Eras)
                WorldLabel(new Vector2(0f, era.MapBottom + TimetravelerLevels.EraHeight - 3f),
                    era.IsOpen(_save) ? era.Name : era.Name + "  (locked)", unit, _title);

            var safe = Screen.safeArea;
            var top = Screen.height - safe.yMax;
            _menuButtonRect = new Rect(safe.x + unit * 0.5f, top + unit * 0.5f, unit * 5f, unit * 2f);
            if (_ui.Button(_menuButtonRect, "Menu", _button)) _back?.Invoke();
            Shadowed(new Rect(safe.x, top + unit * 0.5f, safe.width - unit, unit * 2f), $"Coins: {_save.Coins}", unit,
                new GUIStyle(_nodeLabel) { alignment = TextAnchor.MiddleRight });

            _panelRect = Rect.zero;
            if (_nearLevel != null) LevelPanel(_nearLevel, unit);
            else if (_nearEndless) EndlessPanel(unit);
            else if (_nearPlace != null) PlacePanel(_nearPlace, unit);
            else Shadowed(new Rect(0, Screen.height - safe.y - unit * 3f, Screen.width, unit * 2.5f),
                "Walk to levels", unit, _label);
        }

        void WorldLabel(Vector2 world, string text, float unit, GUIStyle style = null)
        {
            var s = _camera.WorldToScreenPoint(world);
            if (s.z < 0f) return;
            Shadowed(new Rect(s.x - unit * 8f, Screen.height - s.y - unit, unit * 16f, unit * 2f), text, unit, style ?? _nodeLabel);
        }

        /// <summary>Text with a dark shadow: readable on grass and sand.</summary>
        static void Shadowed(Rect r, string text, float unit, GUIStyle style)
        {
            var o = Mathf.Max(1f, unit * 0.07f);
            GUI.color = new Color(0f, 0f, 0f, 0.8f);
            GUI.Label(new Rect(r.x + o, r.y + o, r.width, r.height), text, style);
            GUI.color = Color.white;
            GUI.Label(r, text, style);
        }

        Rect PanelRect(float unit)
        {
            var safe = Screen.safeArea;
            var h = unit * 7.5f;
            return new Rect(safe.x + unit * 0.5f, Screen.height - safe.y - h - unit * 0.5f, safe.width - unit, h);
        }

        void DrawPanelBack(Rect r)
        {
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.65f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        void LevelPanel(TimetravelerLevel level, float unit)
        {
            var r = _panelRect = PanelRect(unit);
            DrawPanelBack(r);
            GUI.Label(new Rect(r.x, r.y + unit * 0.4f, r.width, unit * 1.6f), $"Level {level.Title}", _title);
            var status = _save.IsDone(level) ? $"Done   best coins {_save.LevelBestCoins(level)}"
                : _save.IsOpen(level) ? "New!" : "Locked: finish the previous level first";
            GUI.Label(new Rect(r.x, r.y + unit * 2f, r.width, unit * 1.4f), $"{level.LengthMeters} m   {status}", _label);
            GUI.enabled = _save.IsOpen(level);
            if (_ui.Button(new Rect(r.x + r.width * 0.2f, r.y + unit * 4f, r.width * 0.6f, unit * 2.6f), "Play  (Enter)", _button))
                _playLevel?.Invoke(level);
            GUI.enabled = true;
        }

        void PlacePanel(TimetravelerPlace place, float unit)
        {
            var r = _panelRect = PanelRect(unit);
            DrawPanelBack(r);
            GUI.Label(new Rect(r.x, r.y + unit * 0.4f, r.width, unit * 1.6f), place.Name, _title);
            if (place.Kind == PlaceKind.Npc)
            {
                GUI.Label(new Rect(r.x, r.y + unit * 2.4f, r.width, unit * 2.5f), "NPC (diary): coming soon", _label);
                return;
            }
            var shop = place.Kind == PlaceKind.Shop;
            GUI.Label(new Rect(r.x, r.y + unit * 2f, r.width, unit * 1.4f),
                shop ? "Upgrades for coins" : $"Match 3, earn coins   best {_save.Match3Best(place.Era)}", _label);
            if (_ui.Button(new Rect(r.x + r.width * 0.2f, r.y + unit * 4f, r.width * 0.6f, unit * 2.6f),
                    shop ? "Shop  (Enter)" : "Play  (Enter)", _button))
                _openPlace?.Invoke(place);
        }

        void EndlessPanel(float unit)
        {
            var r = _panelRect = PanelRect(unit);
            DrawPanelBack(r);
            GUI.Label(new Rect(r.x, r.y + unit * 0.4f, r.width, unit * 1.6f), "Endless run", _title);
            GUI.Label(new Rect(r.x, r.y + unit * 2f, r.width, unit * 1.4f),
                _save.EndlessOpen ? $"Best {_save.BestMeters} m" : "Finish all levels of this timeline first", _label);
            GUI.enabled = _save.EndlessOpen;
            if (_ui.Button(new Rect(r.x + r.width * 0.2f, r.y + unit * 4f, r.width * 0.6f, unit * 2.6f), "Run  (Enter)", _button))
                _playEndless?.Invoke();
            GUI.enabled = true;
        }
    }
}
