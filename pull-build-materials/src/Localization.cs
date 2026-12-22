using System.Collections.Generic;
using StormforgeMods.Shared;

namespace PullBuildMaterials;

/// <summary>
/// All visible texts in the game's current language (Lean Localization). Unknown languages fall back to English; the
/// config entry Display.ButtonLabel overrides the button label for every language.
/// Arabic is left in English on purpose: our texts bypass the game's localization scripts, so right-to-left shaping is
/// not guaranteed.
/// </summary>
internal static class Localization
{
    internal sealed class Texts
    {
        public string PullButton;
        public string NoPieceSelected;
        public string NoMaterialsNeeded;
        public string NoStorage;
        public string TransferRejected;
        public string InventoryFull;
        public string Pulled; // {0} = number of items
        public string NothingPulled;
        public string Missing; // {0} = number of items
    }

    private static readonly Texts English = new()
    {
        PullButton = "Pull materials",
        NoPieceSelected = "No building piece selected",
        NoMaterialsNeeded = "This piece needs no materials",
        NoStorage = "No storage nearby",
        TransferRejected = "Transfer was rejected",
        InventoryFull = "Inventory full",
        Pulled = "Pulled {0} items from storage",
        NothingPulled = "Nothing pulled",
        Missing = "{0} missing",
    };

    private static readonly Texts German = new()
    {
        PullButton = "Material holen",
        NoPieceSelected = "Kein Bauteil ausgewählt",
        NoMaterialsNeeded = "Dieses Bauteil braucht kein Material",
        NoStorage = "Kein Lager in der Nähe",
        TransferRejected = "Transfer wurde abgelehnt",
        InventoryFull = "Inventar voll",
        Pulled = "{0} Gegenstände aus dem Lager geholt",
        NothingPulled = "Nichts geholt",
        Missing = "{0} fehlen",
    };

    private static readonly Texts French = new()
    {
        PullButton = "Récupérer matériaux",
        NoPieceSelected = "Aucun élément sélectionné",
        NoMaterialsNeeded = "Cet élément ne nécessite aucun matériau",
        NoStorage = "Aucun stockage à proximité",
        TransferRejected = "Transfert refusé",
        InventoryFull = "Inventaire plein",
        Pulled = "{0} objets récupérés du stockage",
        NothingPulled = "Rien récupéré",
        Missing = "{0} manquants",
    };

    private static readonly Texts Spanish = new()
    {
        PullButton = "Traer materiales",
        NoPieceSelected = "Ninguna pieza seleccionada",
        NoMaterialsNeeded = "Esta pieza no necesita materiales",
        NoStorage = "No hay almacenamiento cerca",
        TransferRejected = "Transferencia rechazada",
        InventoryFull = "Inventario lleno",
        Pulled = "{0} objetos traídos del almacenamiento",
        NothingPulled = "No se trajo nada",
        Missing = "Faltan {0}",
    };

    private static readonly Texts Italian = new()
    {
        PullButton = "Prendi materiali",
        NoPieceSelected = "Nessun elemento selezionato",
        NoMaterialsNeeded = "Questo elemento non richiede materiali",
        NoStorage = "Nessun deposito nelle vicinanze",
        TransferRejected = "Trasferimento rifiutato",
        InventoryFull = "Inventario pieno",
        Pulled = "{0} oggetti presi dal deposito",
        NothingPulled = "Nulla preso",
        Missing = "{0} mancanti",
    };

    private static readonly Texts Portuguese = new()
    {
        PullButton = "Pegar materiais",
        NoPieceSelected = "Nenhuma peça selecionada",
        NoMaterialsNeeded = "Esta peça não precisa de materiais",
        NoStorage = "Nenhum armazenamento por perto",
        TransferRejected = "Transferência recusada",
        InventoryFull = "Inventário cheio",
        Pulled = "{0} itens retirados do armazenamento",
        NothingPulled = "Nada foi pego",
        Missing = "Faltam {0}",
    };

    private static readonly Texts Polish = new()
    {
        PullButton = "Pobierz materiały",
        NoPieceSelected = "Nie wybrano elementu",
        NoMaterialsNeeded = "Ten element nie wymaga materiałów",
        NoStorage = "Brak magazynu w pobliżu",
        TransferRejected = "Transfer odrzucony",
        InventoryFull = "Ekwipunek pełny",
        Pulled = "Pobrano przedmioty z magazynu: {0}",
        NothingPulled = "Nic nie pobrano",
        Missing = "Brakuje: {0}",
    };

    private static readonly Texts Russian = new()
    {
        PullButton = "Забрать материалы",
        NoPieceSelected = "Не выбран элемент постройки",
        NoMaterialsNeeded = "Этому элементу не нужны материалы",
        NoStorage = "Поблизости нет хранилища",
        TransferRejected = "Перенос отклонён",
        InventoryFull = "Инвентарь полон",
        Pulled = "Взято предметов из хранилища: {0}",
        NothingPulled = "Ничего не взято",
        Missing = "Не хватает: {0}",
    };

    private static readonly Texts Ukrainian = new()
    {
        PullButton = "Забрати матеріали",
        NoPieceSelected = "Не вибрано елемент будівлі",
        NoMaterialsNeeded = "Цьому елементу не потрібні матеріали",
        NoStorage = "Поблизу немає сховища",
        TransferRejected = "Перенесення відхилено",
        InventoryFull = "Інвентар повний",
        Pulled = "Взято предметів зі сховища: {0}",
        NothingPulled = "Нічого не взято",
        Missing = "Бракує: {0}",
    };

    private static readonly Texts Turkish = new()
    {
        PullButton = "Malzemeleri al",
        NoPieceSelected = "Yapı parçası seçilmedi",
        NoMaterialsNeeded = "Bu parça malzeme gerektirmiyor",
        NoStorage = "Yakında depo yok",
        TransferRejected = "Aktarım reddedildi",
        InventoryFull = "Envanter dolu",
        Pulled = "Depodan {0} eşya alındı",
        NothingPulled = "Hiçbir şey alınmadı",
        Missing = "{0} eksik",
    };

    private static readonly Texts Dutch = new()
    {
        PullButton = "Materialen ophalen",
        NoPieceSelected = "Geen bouwdeel geselecteerd",
        NoMaterialsNeeded = "Dit bouwdeel heeft geen materialen nodig",
        NoStorage = "Geen opslag in de buurt",
        TransferRejected = "Overdracht geweigerd",
        InventoryFull = "Inventaris vol",
        Pulled = "{0} voorwerpen uit opslag gehaald",
        NothingPulled = "Niets opgehaald",
        Missing = "{0} ontbreken",
    };

    private static readonly Texts Japanese = new()
    {
        PullButton = "素材を取り出す",
        NoPieceSelected = "建築パーツが選択されていません",
        NoMaterialsNeeded = "このパーツに素材は不要です",
        NoStorage = "近くに収納がありません",
        TransferRejected = "移動が拒否されました",
        InventoryFull = "インベントリがいっぱいです",
        Pulled = "収納からアイテムを{0}個取り出しました",
        NothingPulled = "何も取り出していません",
        Missing = "{0}個不足",
    };

    private static readonly Texts Korean = new()
    {
        PullButton = "재료 가져오기",
        NoPieceSelected = "선택된 건축 부품이 없습니다",
        NoMaterialsNeeded = "이 부품은 재료가 필요 없습니다",
        NoStorage = "근처에 보관함이 없습니다",
        TransferRejected = "이동이 거부되었습니다",
        InventoryFull = "인벤토리가 가득 찼습니다",
        Pulled = "보관함에서 아이템 {0}개를 가져왔습니다",
        NothingPulled = "가져온 것이 없습니다",
        Missing = "{0}개 부족",
    };

    private static readonly Texts ChineseSimplified = new()
    {
        PullButton = "取出材料",
        NoPieceSelected = "未选择建筑部件",
        NoMaterialsNeeded = "此部件不需要材料",
        NoStorage = "附近没有储物箱",
        TransferRejected = "转移被拒绝",
        InventoryFull = "背包已满",
        Pulled = "已从储物箱取出 {0} 个物品",
        NothingPulled = "未取出任何物品",
        Missing = "缺少 {0} 个",
    };

    private static readonly Texts ChineseTraditional = new()
    {
        PullButton = "取出材料",
        NoPieceSelected = "未選擇建築部件",
        NoMaterialsNeeded = "此部件不需要材料",
        NoStorage = "附近沒有儲物箱",
        TransferRejected = "轉移被拒絕",
        InventoryFull = "背包已滿",
        Pulled = "已從儲物箱取出 {0} 個物品",
        NothingPulled = "未取出任何物品",
        Missing = "缺少 {0} 個",
    };

    // Keys are normalized language names (GameLanguage.Normalize): lower case, letters only.
    private static readonly Dictionary<string, Texts> Languages = new()
    {
        ["english"] = English,
        ["german"] = German,
        ["french"] = French,
        ["spanish"] = Spanish,
        ["italian"] = Italian,
        ["portuguese"] = Portuguese,
        ["brazilianportuguese"] = Portuguese,
        ["portuguesebrazil"] = Portuguese,
        ["polish"] = Polish,
        ["russian"] = Russian,
        ["ukrainian"] = Ukrainian,
        ["turkish"] = Turkish,
        ["dutch"] = Dutch,
        ["japanese"] = Japanese,
        ["korean"] = Korean,
        ["chinese"] = ChineseSimplified,
        ["chinesesimplified"] = ChineseSimplified,
        ["simplifiedchinese"] = ChineseSimplified,
        ["chinesetraditional"] = ChineseTraditional,
        ["traditionalchinese"] = ChineseTraditional,
    };

    /// <summary>The texts of the game's current language.</summary>
    internal static Texts Current =>
        GameLanguage.Select(Languages, English, Plugin.Logger, Plugin.DiagnosticLogging.Value);

    internal static string ButtonLabel
    {
        get
        {
            var custom = Plugin.ButtonLabel.Value;
            return !string.IsNullOrWhiteSpace(custom) ? custom.Trim() : Current.PullButton;
        }
    }
}
