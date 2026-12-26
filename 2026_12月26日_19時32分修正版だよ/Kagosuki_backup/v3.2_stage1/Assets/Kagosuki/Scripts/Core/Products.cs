namespace Kagosuki
{
    public enum ProductId { Tea, SatsumaAge, Kibinago }

    /// <summary>特産品1つぶんのデータ。文章はここを書き換えれば画面に反映される</summary>
    public class Product
    {
        public ProductId id;
        public string name;
        public string icon;      // Resources/Art/Icons/ の絵の名前
        public string intro;     // 紹介文
        public string request;   // お店のお客さんのセリフ（この商品が正解になる）
    }

    public static class Products
    {
        public static readonly Product[] All =
        {
            new Product
            {
                id = ProductId.Tea, name = "お茶", icon = "product_tea",
                intro = "鹿児島県は全国有数のお茶どころ。あたたかい気候で育った、香りのよいお茶。",
                request = "「ほっと一息つける、香りのいいおみやげはないかしら？」",
            },
            new Product
            {
                id = ProductId.SatsumaAge, name = "さつま揚げ", icon = "product_satsumaage",
                intro = "魚のすり身を揚げた、ほんのり甘い郷土の味。地元では「つけ揚げ」とも呼ばれる。",
                request = "「ごはんにもお酒にも合う、揚げたての郷土の味が食べたいな」",
            },
            new Product
            {
                id = ProductId.Kibinago, name = "甑島のきびなご", icon = "product_kibinago",
                intro = "銀色の帯がきれいな小さな魚。新鮮なものは刺身にして、酢みそで食べる。",
                request = "「せっかく海の近くに来たから、新鮮なお刺身が食べたい！」",
            },
        };

        public static Product Get(ProductId id) => All[(int)id];
    }
}
