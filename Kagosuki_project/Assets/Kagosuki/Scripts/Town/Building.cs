using UnityEngine;
using UnityEngine.EventSystems;

namespace Kagosuki
{
    /// <summary>
    /// 町の建物1軒。クリックは EventSystem（カメラの Physics2DRaycaster）経由で受け取る。
    /// 今は仮の四角で表示し、あとで PixelLab の絵に差し替える（SetSprites）。
    /// </summary>
    public class Building : MonoBehaviour, IPointerClickHandler
    {
        public BuildingState State { get; private set; } = BuildingState.Occupied;
        public OwnerData Owner { get; private set; }
        public int Damage { get; private set; }
        public bool Collapsed { get; private set; }
        public int VacantSinceMonth { get; private set; }

        /// <summary>手続き待ち（所有者さがし・家族の話し合い）が終わる月。-1 なら待っていない</summary>
        public int WaitUntilMonth { get; private set; } = -1;
        public string WaitingReason { get; private set; }
        public bool IsWaiting => WaitUntilMonth >= 0;

        /// <summary>「3番地」のような呼び名</summary>
        public string Label { get; set; } = "";
        public bool IsGrandma { get; set; }
        public Area Area => Areas.At(transform.position);
        /// <summary>再生した家に、もう人が住んでいるか</summary>
        public bool Inhabited { get; private set; }
        /// <summary>再生は終わったが、住む人がまだ決まっていない</summary>
        public bool NeedsResident => !IsGrandma && !Inhabited && (State == BuildingState.Renovated || State == BuildingState.Matched);

        /// <summary>いま相談を待っている家か。マークは、この家にだけ出す</summary>
        public bool Asking { get; private set; }
        public void SetAsking(bool on)
        {
            if (Asking == on) return;
            Asking = on;
            Refresh();
        }

        public void SetInhabited(bool on)
        {
            Inhabited = on;
            Refresh();
        }
        public Sprite HouseSprite => houseSprite;
        public Sprite CurrentSprite => body.sprite;
        public Color CurrentTint => body.color;

        SpriteRenderer glow;
        TownManager town;
        Sprite houseSprite; // この区画の「人が住んでいる家」の絵（ランダムに決める）
        SpriteRenderer body;
        SpriteRenderer marker;
        float markerBaseY;

        public void Init(TownManager t)
        {
            town = t;
            houseSprite = BuildingArt.RandomHouse(Area);

            body = gameObject.AddComponent<SpriteRenderer>();
            body.sprite = PlaceholderArt.Square;
            // 手前（画面の下）の建物ほど前に描く。屋根が重なっても自然に見える
            body.sortingOrder = -Mathf.RoundToInt(transform.position.y * 10f);
            var col = gameObject.AddComponent<BoxCollider2D>();
            col.size = Vector2.one;

            var m = new GameObject("TaskMarker");
            m.transform.SetParent(transform, false);
            m.transform.localPosition = new Vector3(0f, 0.62f, 0f);
            markerBaseY = 0.62f; // 高すぎると、うしろの家のマークに見える
            marker = m.AddComponent<SpriteRenderer>();
            var markerArt = Resources.Load<Sprite>("Art/Icons/task_marker");
            // 吹き出しの絵（32px = 0.5マス）があればそれを、なければ仮の丸を使う
            marker.sprite = markerArt != null ? markerArt : PlaceholderArt.Circle;
            m.transform.localScale = Vector3.one * (markerArt != null ? 1.1f : 0.45f);
            marker.sortingOrder = 1000;

            // 明かりのともった家の、窓まわりのあたたかい光
            glow = new GameObject("Glow").AddComponent<SpriteRenderer>();
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = new Vector3(0f, -0.05f, 0f);
            glow.sprite = PlaceholderArt.Glow;
            glow.sortingOrder = body.sortingOrder + 1;

            Refresh();
        }

        void Update()
        {
            if (glow.enabled)
                glow.color = new Color(1f, 0.8f, 0.4f, 0.32f + Mathf.Sin(Time.time * 1.5f + transform.position.x) * 0.06f);

            // タスクマークをふわふわ上下させる
            if (marker != null && marker.enabled)
            {
                var p = marker.transform.localPosition;
                p.y = markerBaseY + Mathf.Sin(Time.time * 4f + transform.position.x) * 0.06f;
                marker.transform.localPosition = p;
            }
        }

        public void MakeVacant(OwnerData owner, int month)
        {
            State = BuildingState.Vacant;
            Owner = owner;
            Damage = 0;
            Collapsed = false;
            Inhabited = false;
            VacantSinceMonth = month;
            WaitUntilMonth = -1;
            Refresh();
        }

        public void SetState(BuildingState s)
        {
            State = s;
            if (s != BuildingState.Vacant)
            {
                Damage = 0;
                Collapsed = false;
            }
            Refresh();
        }

        /// <summary>傷みを1段階進める。新しい傷みの値を返す（最大3）</summary>
        public int AddDamage()
        {
            Damage = Mathf.Min(3, Damage + 1);
            Refresh();
            return Damage;
        }

        public void MarkCollapsed()
        {
            Collapsed = true;
            Refresh();
            StartCoroutine(Dust());
        }

        /// <summary>倒れたときに舞い上がる土ぼこり</summary>
        System.Collections.IEnumerator Dust()
        {
            var puffs = new SpriteRenderer[12];
            for (int i = 0; i < puffs.Length; i++)
            {
                puffs[i] = new GameObject("Dust").AddComponent<SpriteRenderer>();
                puffs[i].transform.SetParent(transform, false);
                puffs[i].sprite = PlaceholderArt.Glow;
                puffs[i].sortingOrder = body.sortingOrder + 2;
            }
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 2.5f)
            {
                for (int i = 0; i < puffs.Length; i++)
                {
                    float a = i * Mathf.PI * 2f / puffs.Length;
                    puffs[i].transform.localPosition = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.5f, 0f) * (0.15f + t * 0.6f);
                    puffs[i].transform.localScale = Vector3.one * (0.35f + t * 0.6f);
                    puffs[i].color = new Color(0.72f, 0.64f, 0.54f, 0.9f * (1f - t));
                }
                yield return null;
            }
            foreach (var p in puffs) Destroy(p.gameObject);
        }

        public BuildingSave Save() => new BuildingSave
        {
            state = State, house = houseSprite != null ? houseSprite.name : "", hasOwner = Owner != null, owner = Owner,
            damage = Damage, collapsed = Collapsed, vacantSince = VacantSinceMonth, inhabited = Inhabited,
            waitUntil = WaitUntilMonth, waitReason = WaitingReason,
        };

        public void Load(BuildingSave s)
        {
            State = s.state;
            var art = BuildingArt.Load(s.house);
            if (art != null) houseSprite = art;
            Owner = s.hasOwner ? s.owner : null;
            Damage = s.damage;
            Collapsed = s.collapsed;
            VacantSinceMonth = s.vacantSince;
            Inhabited = s.inhabited;
            WaitUntilMonth = s.waitUntil;
            WaitingReason = s.waitReason;
            Refresh();
        }

        public void StartWaiting(int untilMonth, string reason)
        {
            WaitUntilMonth = untilMonth;
            WaitingReason = reason;
            Refresh();
        }

        public void EndWaiting()
        {
            WaitUntilMonth = -1;
            WaitingReason = null;
            Refresh();
        }

        public void Refresh()
        {
            if (body == null) return;

            var art = StateSprite();
            if (art != null)
            {
                body.sprite = art;
                body.color = ArtTint();
            }
            else
            {
                body.sprite = PlaceholderArt.Square;
                body.color = BodyColor();
            }

            // 住む人が決まるまでは、明かりはともらない
            glow.enabled = Inhabited || State == BuildingState.Facility || State == BuildingState.Plaza;

            bool showMarker = State == BuildingState.Vacant && !IsWaiting && (Asking || IsGrandma);
            marker.enabled = showMarker;
            if (showMarker) marker.color = Collapsed || Damage >= 2 ? new Color(1f, 0.35f, 0.3f) : new Color(1f, 0.85f, 0.2f); // 赤は、いそぎ
        }

        Sprite StateSprite() => State switch
        {
            BuildingState.Occupied => houseSprite,
            BuildingState.Matched => houseSprite,
            BuildingState.Vacant => Collapsed ? BuildingArt.Ruin : Damage >= 2 ? BuildingArt.Broken : BuildingArt.Vacant,
            BuildingState.Renovated => BuildingArt.Renovated,
            BuildingState.Facility => BuildingArt.Facility,
            BuildingState.Plaza => BuildingArt.Plaza,
            _ => null,
        };

        /// <summary>空き家は傷むほど暗く、倒壊したらさらに暗くする</summary>
        Color ArtTint()
        {
            if (NeedsResident) return new Color(0.72f, 0.74f, 0.82f);
            if (State != BuildingState.Vacant) return Color.white;
            if (Collapsed && body.sprite == BuildingArt.Ruin) return Color.white;
            if (Collapsed) return new Color(0.38f, 0.34f, 0.34f);
            float v = 0.92f - Damage * 0.13f;
            return new Color(v, v, v * 0.95f);
        }

        Color BodyColor()
        {
            switch (State)
            {
                case BuildingState.Occupied: return new Color(0.82f, 0.72f, 0.56f);
                case BuildingState.Renovated: return new Color(0.98f, 0.78f, 0.45f);
                case BuildingState.Facility: return new Color(0.92f, 0.5f, 0.42f);
                case BuildingState.Matched: return new Color(0.62f, 0.82f, 0.62f);
                case BuildingState.Plaza: return new Color(0.45f, 0.7f, 0.38f);
                case BuildingState.Vacant:
                    if (Collapsed) return new Color(0.25f, 0.22f, 0.22f);
                    float v = 0.62f - Damage * 0.1f;
                    return new Color(v, v, v + 0.03f);
            }
            return Color.white;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            // 右クリック・ホイールボタンや、マップをドラッグで動かしたあとの指離しはクリックにしない
            if (eventData.button != PointerEventData.InputButton.Left) return;
            if (CameraController.SuppressClick) return;
            if (!town.ZoomInFirst(transform.position)) town.OnBuildingClicked(this);
        }
    }
}
