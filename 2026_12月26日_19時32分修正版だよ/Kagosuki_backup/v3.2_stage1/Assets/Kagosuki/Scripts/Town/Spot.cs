using UnityEngine;
using UnityEngine.EventSystems;

namespace Kagosuki
{
    public enum SpotKind { CityHall, Company, Shop }

    /// <summary>市役所・会社・お店。用事があるときだけ、上にマークが出る</summary>
    public class Spot : MonoBehaviour, IPointerClickHandler
    {
        public SpotKind Kind { get; private set; }

        SpriteRenderer marker;
        System.Action<Spot> onClick;

        public static string Label(SpotKind k) => k switch
        {
            SpotKind.CityHall => "市役所",
            SpotKind.Company => "食品会社",
            _ => "特産品のお店",
        };

        public static Sprite Art(SpotKind k) => Resources.Load<Sprite>("Art/Buildings/" + k switch
        {
            SpotKind.CityHall => "cityhall",
            SpotKind.Company => "company",
            _ => "shop",
        });

        public void Init(SpotKind kind, System.Action<Spot> clicked)
        {
            Kind = kind;
            onClick = clicked;

            var body = gameObject.AddComponent<SpriteRenderer>();
            body.sprite = Art(kind);
            if (body.sprite == null) body.sprite = PlaceholderArt.Square;
            body.sortingOrder = -Mathf.RoundToInt(transform.position.y * 10f);
            gameObject.AddComponent<BoxCollider2D>().size = Vector2.one;

            marker = new GameObject("TaskMarker").AddComponent<SpriteRenderer>();
            marker.transform.SetParent(transform, false);
            marker.transform.localScale = Vector3.one * 1.1f;
            marker.sprite = Resources.Load<Sprite>("Art/Icons/marker_" + kind.ToString().ToLowerInvariant());
            marker.sortingOrder = 1000;
            SetMarker(false);
        }

        public void SetMarker(bool on) => marker.enabled = on && marker.sprite != null;

        void Update()
        {
            marker.transform.localPosition = new Vector3(0f, 0.85f + Mathf.Sin(Time.time * 4f + transform.position.x) * 0.06f, 0f);
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || CameraController.SuppressClick) return;
            onClick(this);
        }
    }
}
