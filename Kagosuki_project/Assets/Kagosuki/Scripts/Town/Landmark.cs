using UnityEngine;
using UnityEngine.EventSystems;

namespace Kagosuki
{
    public enum LandmarkKind { Station, Guide, Plant, Market, Port }

    /// <summary>駅・案内所・加工場・直売所・港。クリックすると、その場所の話とできることを出す</summary>
    public class Landmark : MonoBehaviour, IPointerClickHandler
    {
        public LandmarkKind Kind { get; private set; }
        System.Action<Landmark> onClick;

        public static string Label(LandmarkKind k) => k switch
        {
            LandmarkKind.Station => "川内駅",
            LandmarkKind.Guide => "入来麓 案内所",
            LandmarkKind.Plant => "特産品の加工場",
            LandmarkKind.Market => "農産物の直売所",
            _ => "港",
        };

        public static Sprite Art(LandmarkKind k) => Resources.Load<Sprite>("Art/Buildings/" + k.ToString().ToLowerInvariant());

        public void Init(LandmarkKind kind, System.Action<Landmark> clicked)
        {
            Kind = kind;
            onClick = clicked;
            var body = gameObject.AddComponent<SpriteRenderer>();
            body.sprite = Art(kind);
            if (body.sprite == null) body.sprite = PlaceholderArt.Square;
            body.sortingOrder = -Mathf.RoundToInt(transform.position.y * 10f);
            gameObject.AddComponent<BoxCollider2D>().size = body.sprite.bounds.size;
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || CameraController.SuppressClick) return;
            onClick(this);
        }
    }
}
