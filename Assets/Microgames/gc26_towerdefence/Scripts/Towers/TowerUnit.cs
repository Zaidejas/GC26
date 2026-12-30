using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>Which enemy in range a tower shoots.</summary>
    public enum TargetMode
    {
        /// <summary>Furthest along its path (closest to the castle). Default.</summary>
        First,
        /// <summary>Least far along its path.</summary>
        Last,
        /// <summary>Most HP + shield.</summary>
        Strongest,
        /// <summary>Nearest to the tower.</summary>
        Closest,
    }

    /// <summary>
    /// A built tower: picks a target in range by its TargetMode and attacks it according to TowerData.attack.
    /// Three levels: each upgrade gives +40% damage and +10% range (Frost also slows more) and costs 75%, then 100% of the base price.
    /// Selling refunds 50% of all gold spent on it (GDD section 5; the prototype had 70%).
    /// </summary>
    public class TowerUnit : MonoBehaviour
    {
        public const int MaxLevel = 2; // 0 = base, then 2 upgrades
        const float UpgradeDamage = 1.4f;
        const float UpgradeRange = 1.1f;
        static readonly float[] UpgradeCostShare = { 0.75f, 1f };
        const float SellRefund = 0.5f;

        public TowerData Data { get; private set; }
        public int SlotIndex { get; private set; }
        public int Level { get; private set; }
        /// <summary>All gold paid for this tower (build + upgrades).</summary>
        public int Spent { get; private set; }
        public TargetMode Mode { get; private set; } = TargetMode.First;

        public float Damage => DamageAt(Level);
        public float Range => RangeAt(Level);
        public float DamageAt(int level) => Data.damage * Mathf.Pow(UpgradeDamage, level);
        public float RangeAt(int level) => Data.range * Mathf.Pow(UpgradeRange, level);

        /// <summary>Shots per second, with the bonus cards (LevelPerks).</summary>
        float FireRate => Data.fireRate * (1f + LevelPerks.Sum(PerkEffect.FireRate, Data));

        public bool CanUpgrade => Level < MaxLevel;
        /// <summary>Price of the next upgrade, or 0 at max level.</summary>
        public int UpgradeCost => CanUpgrade ? Mathf.RoundToInt(Data.cost * UpgradeCostShare[Level]
            * (1f - LevelPerks.Sum(PerkEffect.UpgradeDiscount, Data))) : 0;
        public int SellValue => Mathf.FloorToInt(Spent * SellRefund);

        WaveSpawner _enemies;
        PlaceholderArt _art;
        Transform _effects;
        PoolManager _pool;
        TextMeshPro _label;
        float _cooldown;
        float _popAge = 1f; // 0..1 while the build/upgrade "pop" plays
        const float PlaceholderSize = 0.8f;
        float _bodySize = PlaceholderSize;

        // Sprite look (optional): base per level and a weapon that turns to its target and plays its shot.
        SpriteRenderer _base;
        SpriteRenderer _weapon;
        Sprite[] _baseFrames;
        Sprite[] _weaponFrames;
        float _shotAge = 1f;
        float _aim; // degrees counter-clockwise from up; turns smoothly even when the sheet shows 8 directions
        // Attack animation with a charge (TowerData.baseShotFrame or weaponShotFrame): seconds since the charge
        // began, < 0 while resting, and the frame shown now.
        float _chargeAge = -1f;
        bool _chargeFired;
        int _chargeFrame;
        // The shell gathering inside the weapon while it charges (TowerData.shotSheet, optional).
        SpriteRenderer _shell;
        Sprite[] _shellFrames;
        // The mark on the enemy the tower has picked (TowerData.markFrames, optional).
        SpriteRenderer _mark;
        Sprite[] _markFrames;
        EnemyUnit _marked;
        int _markedLife;
        float _markAge;
        const float MarkFps = 10f;
        // "I cannot shoot at that one" (TowerData.airToken, optional).
        SpriteRenderer _airToken;
        Sprite[] _airFrames;
        float _airShown; // 0 hidden .. 1 whole
        const float AirTokenSeconds = 0.3f; // to appear or to dissolve
        const int AirTokenOrder = 42; // over the enemies and their bars
        bool BaseAnimates => _base != null && Data.baseShotFrame >= 1 && _baseFrames.Length > Data.baseShotFrame;
        int WeaponRows => Mathf.Max(1, _weaponFrames.Length / Mathf.Max(1, Data.weaponDirections));
        bool WeaponCharges => _weapon != null && _weaponFrames != null && Data.weaponShotFrame >= 1 && WeaponRows > Data.weaponShotFrame;
        const float ShotSeconds = 0.35f;
        // Aiming weapons follow their target all the time and shoot once they point at it.
        const float TurnDegreesPerSecond = 300f;
        const float AimToleranceDegrees = 12f;
        const float PopSeconds = 0.3f;
        // Over everyone on the ground (10-12, their deaths up to 14), so a tall one (Stump) does not hide a barrel;
        // under the lanterns (20) and the flying ones (21). The tower takes 15-19.
        const int Order = 16;

        public static TowerUnit Build(TowerData data, int slot, Vector3 position, Transform parent,
            WaveSpawner enemies, PlaceholderArt art, Transform effects, PoolManager pool)
        {
            var body = art.NewShape(data.displayName, art.Square, parent, position, 0.8f, data.color, Order);
            var tower = body.gameObject.AddComponent<TowerUnit>();
            tower.Data = data;
            tower.SlotIndex = slot;
            tower.Spent = data.cost;
            tower._enemies = enemies;
            tower._art = art;
            tower._effects = effects;
            tower._pool = pool;

            // Letter on top, so towers can be told apart before there is art. "+" marks each upgrade.
            var label = new GameObject("Letter").AddComponent<TextMeshPro>();
            TowerdefenceFont.Apply(label);
            label.transform.SetParent(body.transform, false);
            label.enableAutoSizing = true; // fit the text inside the square whatever the font
            label.fontSizeMin = 0.5f;
            label.fontSizeMax = 8f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.rectTransform.sizeDelta = new Vector2(0.75f, 0.75f);
            label.GetComponent<MeshRenderer>().sortingOrder = Order + 1;
            tower._label = label;

            bool hasWeapon = data.weaponSheets != null && data.weaponSheets.Length > 0 && data.weaponSheets[0] != null;
            if (data.baseSheet != null || hasWeapon)
            {
                // Real art: the square stays invisible, the base and the weapon are children.
                body.sprite = null;
                tower._bodySize = 1f;
                label.gameObject.SetActive(false);
            }
            if (data.baseSheet != null)
            {
                tower._baseFrames = art.Frames(data.baseSheet, data.baseFrameWidth, data.baseFrameHeight, new Vector2(0.5f, 0f), data.pixelsPerTile);
                tower._base = art.NewShape("Base", tower._baseFrames[0], body.transform, position, 1f, Color.white, Order);
                tower._base.transform.localPosition = data.baseOffset;
            }
            if (hasWeapon)
            {
                // Without a base the weapon is the whole tower, so it is drawn in the order of the bases.
                tower._weapon = art.NewShape("Weapon", null, body.transform, position, 1f, Color.white, data.baseSheet != null ? Order + 2 : Order);
                tower._weapon.transform.localPosition = data.weaponOffset;
                if (data.shotSheet != null && data.shotChargeFrames > 0)
                {
                    tower._shellFrames = data.ShotFrames(art);
                    tower._shell = art.NewShape("Shell", null, tower._weapon.transform, tower._weapon.transform.position, 1f, Color.white, Order + 3);
                    tower._shell.transform.localPosition = Vector3.up * data.weaponMuzzle;
                }
                if (data.weaponPlate != null)
                {
                    var plate = art.Frames(data.weaponPlate, data.weaponPlate.width, data.weaponPlate.height,
                        new Vector2(0.5f, 0.5f), data.pixelsPerTile)[0];
                    art.NewShape("Plate", plate, body.transform, position, 1f, Color.white, data.baseSheet != null ? Order + 1 : Order - 1)
                        .transform.localPosition = data.weaponOffset;
                }
            }

            if (data.trailSheet != null && data.markFrames > 0)
            {
                tower._markFrames = data.TrailFrames(art);
                tower._mark = art.NewShape("Mark", null, body.transform, position, 1f, Color.white, 28); // over the enemies
            }

            if (data.airToken != null && !data.hitsAir)
            {
                tower._airFrames = art.Frames(data.airToken, data.airToken.height, data.airToken.height, new Vector2(0.5f, 0f), 32);
                tower._airToken = art.NewShape("AirToken", tower._airFrames[0], body.transform, position, 1f, Color.white, AirTokenOrder);
                tower._airToken.transform.localPosition = Vector3.up * data.tapTop;
                tower._airToken.enabled = false;
            }

            tower.RefreshLabel();
            tower._popAge = 0f;
            body.transform.localScale = Vector3.one * tower._bodySize * 0.6f;
            return tower;
        }

        /// <summary>Raises the level. The caller has already taken UpgradeCost from the player.</summary>
        public void Upgrade(int pricePaid)
        {
            if (!CanUpgrade) return;
            Level++;
            Spent += pricePaid;
            RefreshLabel();
            _popAge = 0f;
        }

        /// <summary>The Bud's hands hold it (BossGrab): it does not shoot any more; `sinking`: seen only inside the mask.</summary>
        public void Seize(Vector3 at, bool sinking)
        {
            enabled = false;
            if (_mark != null) _mark.sprite = null;
            if (_airToken != null) _airToken.enabled = false;
            transform.localScale = Vector3.one * _bodySize;
            transform.position = at;
            if (!sinking) return;
            foreach (var part in GetComponentsInChildren<SpriteRenderer>()) part.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        }

        public void CycleMode()
        {
            Mode = (TargetMode)(((int)Mode + 1) % System.Enum.GetValues(typeof(TargetMode)).Length);
        }

        void RefreshLabel()
        {
            _label.text = Data.letter + new string('+', Level);
            if (_base != null && !BaseAnimates) _base.sprite = _baseFrames[Mathf.Min(Level, _baseFrames.Length - 1)];
            if (_weapon != null)
            {
                var sheets = Data.weaponSheets;
                var sheet = sheets[Mathf.Min(Level, sheets.Length - 1)];
                if (sheet == null) sheet = sheets[0];
                int size = Data.weaponDirections > 1 ? sheet.width / Data.weaponDirections : sheet.height;
                _weaponFrames = _art.Frames(sheet, size, size, new Vector2(0.5f, 0.5f), Data.pixelsPerTile);
                ShowWeapon();
            }
        }

        /// <summary>The mark closes in on a newly picked enemy, stays on it and blinks while the tower charges.</summary>
        void ShowMark()
        {
            if (_mark == null) return;
            var target = PickTarget();
            if (target == null)
            {
                _marked = null;
                _mark.sprite = null;
                return;
            }
            if (target != _marked || target.Life != _markedLife)
            {
                _marked = target;
                _markedLife = target.Life;
                _markAge = 0f;
            }
            else _markAge += Time.deltaTime;
            int count = Data.markFrames, first = 1 + Data.trailFrames;
            int frame = Mathf.Min(Mathf.FloorToInt(_markAge * MarkFps), Mathf.Max(0, count - 2));
            bool charging = _chargeAge >= 0f && !_chargeFired;
            if (charging && frame == count - 2 && Mathf.FloorToInt(_chargeAge * MarkFps) % 2 == 1) frame = count - 1;
            _mark.sprite = _markFrames[Mathf.Min(first + frame, _markFrames.Length - 1)];
            _mark.transform.position = target.transform.position;
        }

        void LateUpdate()
        {
            ShowMark();

            // Weapon shot: play the sheet once, then back to the resting frame.
            if (_weapon != null && _weaponFrames != null)
            {
                if (_shotAge < 1f) _shotAge = Mathf.Min(1f, _shotAge + Time.deltaTime / ShotSeconds);
                ShowWeapon();
            }

            if (_popAge >= 1f) return;
            // Grows from 60% with a little bounce over the top.
            _popAge = Mathf.Min(1f, _popAge + Time.deltaTime / PopSeconds);
            float s = Mathf.Lerp(0.6f, 1f, _popAge) + 0.18f * Mathf.Sin(Mathf.PI * _popAge);
            transform.localScale = Vector3.one * _bodySize * s;
        }

        void Update()
        {
            if (_cooldown > 0f) _cooldown -= Time.deltaTime;
            if (_airToken != null) ShowAirToken();

            if (BaseAnimates)
            {
                ChargeAndFire(true, _baseFrames.Length, Data.baseShotFrame, Data.baseShotFps);
                _base.sprite = _baseFrames[_chargeFrame];
                return;
            }

            bool aims = _weapon != null && Data.weaponAims;
            if (!aims)
            {
                if (_cooldown > 0f) return;
                var target = PickTarget();
                if (target == null) return;
                _cooldown = 1f / FireRate;
                Fire(target);
                return;
            }

            // Track every frame, so the player sees which enemy the tower picked; turn at a steady speed.
            var aimed = PickTarget();
            bool onTarget = false;
            if (aimed != null)
            {
                Vector3 d = aimed.transform.position - _weapon.transform.position;
                float want = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f;
                _aim = Mathf.MoveTowardsAngle(_aim, want, TurnDegreesPerSecond * Time.deltaTime);
                onTarget = Mathf.Abs(Mathf.DeltaAngle(_aim, want)) <= AimToleranceDegrees;
            }
            if (WeaponCharges)
            {
                // Runs without a target too: a charge that has begun plays out.
                ChargeAndFire(onTarget, WeaponRows, Data.weaponShotFrame, Data.weaponShotFps);
                ShowShell();
                return;
            }
            if (_cooldown > 0f || !onTarget) return;
            _cooldown = 1f / FireRate;
            Fire(aimed);
        }

        /// <summary>
        /// Weapon sprite for the current shot frame and aim. One direction: the sprite turns to the aim.
        /// More: the sheet's column nearest to the aim, turned by weaponFineTurn of the angle that is left.
        /// </summary>
        void ShowWeapon()
        {
            int dirs = Mathf.Max(1, Data.weaponDirections);
            int rows = WeaponRows;
            int row = WeaponCharges ? _chargeFrame
                : _shotAge >= 1f ? 0 : Mathf.Min(rows - 1, 1 + Mathf.FloorToInt(_shotAge * (rows - 1)));
            float step = 360f / dirs;
            int dir = dirs == 1 ? 0 : Mathf.RoundToInt(Mathf.Repeat(_aim, 360f) / step) % dirs;
            if (dirs > 1 && dirs % 2 == 0 && Data.weaponStraightDegrees > 0f)
            {
                // Straight columns (even) cover weaponStraightDegrees around their angle, the diagonals the rest.
                float half = Data.weaponStraightDegrees / 2f;
                float a = Mathf.Repeat(_aim + half, 360f);
                int pair = Mathf.FloorToInt(a / (2f * step));
                dir = (pair * 2 + (a - pair * 2f * step < Data.weaponStraightDegrees ? 0 : 1)) % dirs;
            }
            _weapon.sprite = _weaponFrames[Mathf.Min(row * dirs + dir, _weaponFrames.Length - 1)];
            // The drawn direction, plus a share of what is left to the target (at most half a step).
            float turn = dirs == 1 ? _aim : Mathf.DeltaAngle(dir * step, _aim) * Data.weaponFineTurn;
            _weapon.transform.rotation = Quaternion.Euler(0f, 0f, turn);
        }

        /// <summary>The shell gathers in the weapon during the charge; once the shot has left, the projectile shows it.</summary>
        void ShowShell()
        {
            if (_shell == null) return;
            if (_chargeAge < 0f || _chargeFired)
            {
                _shell.sprite = null;
                return;
            }
            float chargeSeconds = Mathf.Max(1, Data.weaponShotFrame - 1) / Data.weaponShotFps;
            int last = Mathf.Min(Data.shotChargeFrames, _shellFrames.Length) - 1;
            _shell.sprite = _shellFrames[Mathf.Clamp(Mathf.FloorToInt(_chargeAge / chargeSeconds * (last + 1)), 0, last)];
        }

        /// <summary>
        /// Towers with a charge: an enemy in range starts the attack animation (frames 1..), the shot leaves on
        /// shotFrame at whoever is the target then, the rest of the frames play out. Sets _chargeFrame.
        /// </summary>
        void ChargeAndFire(bool canStart, int frames, int shotFrame, float fps)
        {
            if (_chargeAge < 0f)
            {
                if (!canStart || _cooldown > 0f || PickTarget() == null) return;
                _chargeAge = 0f;
                _chargeFired = false;
                // The next charge may start only once this one has played out, however fast the tower shoots.
                _cooldown = Mathf.Max(1f / FireRate, (frames - 1) / fps);
            }
            else _chargeAge += Time.deltaTime;

            int frame = 1 + Mathf.FloorToInt(_chargeAge * fps);
            if (!_chargeFired && frame >= shotFrame)
            {
                _chargeFired = true;
                var target = PickTarget(); // the enemy may have left or died while the tower charged
                if (target != null) Fire(target);
            }
            if (frame >= frames)
            {
                _chargeAge = -1f;
                frame = 0;
            }
            _chargeFrame = frame;
        }

        void ShowAirToken()
        {
            _airShown = Mathf.MoveTowards(_airShown, SeesFlying() ? 1f : 0f, Time.deltaTime / AirTokenSeconds);
            _airToken.enabled = _airShown > 0f;
            if (!_airToken.enabled) return;
            _airToken.sprite = _airFrames[Mathf.Clamp(Mathf.CeilToInt(_airShown * _airFrames.Length) - 1, 0, _airFrames.Length - 1)];
            // Over the tower; near the upper panels it comes down on it, so they do not cover it.
            var view = FieldCameraFit.Current;
            float y = transform.position.y + Data.tapTop;
            if (view != null) y = Mathf.Min(y, view.HudBottom - _airToken.bounds.size.y - 0.05f);
            _airToken.transform.position = new Vector3(transform.position.x, y, 0f);
        }

        /// <summary>A flying enemy is in range (also while the tower shoots at others: they come together).</summary>
        bool SeesFlying()
        {
            foreach (var e in _enemies.Alive)
                if (e != null && e.IsAlive && e.Data.flying
                    && (e.transform.position - transform.position).sqrMagnitude <= Range * Range) return true;
            return false;
        }

        EnemyUnit PickTarget()
        {
            EnemyUnit best = null;
            float bestScore = float.MinValue;
            float range2 = Range * Range;
            bool hunt = Data.huntsDrillers && Tunnels.Current != null && Tunnels.Current.AnyFree;
            foreach (var e in _enemies.Alive)
            {
                if (e == null || !e.IsAlive) continue;
                if (e.Data.flying && !Data.hitsAir) continue;
                float d2 = (e.transform.position - transform.position).sqrMagnitude;
                if (d2 > range2) continue;

                float score = Mode switch
                {
                    TargetMode.First => e.Progress,
                    TargetMode.Last => -e.Progress,
                    TargetMode.Strongest => e.Hp + e.Shield,
                    _ => -d2, // Closest
                };
                if (hunt && e.Data.digSpeed > 0f) score += 1000000f;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = e;
                }
            }
            return best;
        }

        void Fire(EnemyUnit target)
        {
            GameSounds.Play(Data.shotSound, Data.shotVolume);
            if (_weapon != null) _shotAge = 0f; // aiming weapons already point at the target (Update)
            var origin = transform.position + (Vector3)Data.shotOrigin;
            if (_weapon != null && Data.weaponMuzzle > 0f)
                origin = _weapon.transform.position + Quaternion.Euler(0f, 0f, _aim) * Vector3.up * Data.weaponMuzzle;

            switch (Data.attack)
            {
                case TowerAttack.Projectile:
                    TowerProjectile.Launch(Data, Level, Damage, origin, target, _enemies, _art, _effects, _pool);
                    break;

                case TowerAttack.Hitscan:
                    if (Data.trailSheet != null) ShotTrail.Show(Data, origin, target.transform.position, _art, _effects, _pool);
                    else _art.FlashLine(origin, target.transform.position, new Color(0.88f, 0.75f, 0.9f), 0.06f, 0.1f, _effects);
                    target.TakeDamage(Damage * LevelPerks.DamageFactor(Data, target.Data), Data.ignoresArmor);
                    break;

                case TowerAttack.Chain:
                    var hit = ChainTargets(target);
                    var from = origin;
                    foreach (var e in hit)
                    {
                        if (Data.trailSheet != null) ShowBolt(from, e.transform.position, e == hit[0]);
                        else _art.FlashLightning(from, e.transform.position, new Color(1f, 0.95f, 0.46f), 0.06f, 0.14f, _effects);
                        from = e.transform.position;
                    }
                    foreach (var e in hit)
                        e.TakeDamage(Damage, Data.ignoresArmor);
                    break;
            }
        }

        /// <summary>The drawn lightning of one jump and the spark where it lands.</summary>
        void ShowBolt(Vector3 from, Vector3 to, bool first)
        {
            ShotTrail.Show(Data, from, to, _art, _effects, _pool, first);
            int spark = 1 + Data.trailFrames + Data.markFrames;
            var frames = Data.TrailFrames(_art);
            if (Data.trailHitFrames > 0 && spark + Data.trailHitFrames <= frames.Length)
                _art.PlayOnce(frames, spark, Data.trailHitFrames, Data.trailFps, to, 1f, Random.value < 0.5f, 31, _effects);
        }

        /// <summary>The target, then each time the nearest not-yet-hit enemy within the jump range.</summary>
        List<EnemyUnit> ChainTargets(EnemyUnit first)
        {
            var hit = new List<EnemyUnit> { first };
            var last = first;
            int count = Data.chainCount + Mathf.RoundToInt(LevelPerks.Sum(PerkEffect.ChainTargets, Data));
            float jump2 = Data.chainJumpRange * Data.chainJumpRange;
            while (hit.Count < count)
            {
                EnemyUnit next = null;
                float nearest = jump2;
                foreach (var e in _enemies.Alive)
                {
                    if (e == null || !e.IsAlive || hit.Contains(e)) continue;
                    float d2 = (e.transform.position - last.transform.position).sqrMagnitude;
                    if (d2 <= nearest)
                    {
                        nearest = d2;
                        next = e;
                    }
                }
                if (next == null) break;
                hit.Add(next);
                last = next;
            }
            return hit;
        }
    }
}
