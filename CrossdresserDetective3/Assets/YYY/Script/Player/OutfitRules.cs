// 商店、读档和回放共用的主角服装规则。编号对应 Spine 皮肤后缀。
internal static class OutfitRules
{
    public const int Bunny = 3;
    private const int WhiteBridal = 4;
    public const int CamoBodysuit = 7;
    private const int Tights = 3;
    private const int TightsPanties = 3;

    public static bool ReplacesSkirt(int clothesIndex)
    {
        return clothesIndex == Bunny || clothesIndex == WhiteBridal || clothesIndex == CamoBodysuit;
    }

    public static void ResolveTights(ref int clothesIndex, ref int stockingsIndex, ref int pantiesIndex,
        GameFlowData.EquipPart? changedPart = null)
    {
        // 后选的衣物优先。旧档没有穿戴顺序，冲突时保留裤袜，卸下整件花嫁装。
        if (stockingsIndex == Tights && clothesIndex == WhiteBridal)
        {
            if (changedPart == GameFlowData.EquipPart.Clothes)
                stockingsIndex = 0;
            else
                clothesIndex = 0;
        }

        // 裤袜和专用内裤部件必须一起穿脱，普通丝袜之间切换时保留原内裤。
        if (stockingsIndex == Tights)
        {
            if (changedPart == GameFlowData.EquipPart.Panties && pantiesIndex != TightsPanties)
                stockingsIndex = 0;
            else
                pantiesIndex = TightsPanties;
        }
        else if (pantiesIndex == TightsPanties)
        {
            pantiesIndex = 1;
        }
    }

    public static int GetBeltIndex(int clothesIndex, int stockingsIndex, int pantiesIndex)
    {
        // 光腿或连裤袜都没有可连接的袜口。
        if (stockingsIndex == 0 || stockingsIndex == Tights)
            return 0;

        // 花嫁吊带连在衣装上，优先于普通吊带，与内裤款式无关。
        if (clothesIndex == WhiteBridal)
            return 2;

        return stockingsIndex == 1 && pantiesIndex != 0 && pantiesIndex != TightsPanties &&
            pantiesIndex != 10 && pantiesIndex != 11 ? 1 : 0;
    }
}
