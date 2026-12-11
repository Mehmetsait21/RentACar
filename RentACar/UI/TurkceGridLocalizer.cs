using DevExpress.XtraGrid.Localization;

namespace RentACar.UI
{
    /// <summary>
    /// GridControl üzerindeki hazır İngilizce yazıları Türkçeleştirir.
    /// GridLocalizer'dan türer; sadece burada çevrilen yazılar değişir,
    /// çevirisi olmayanlar için DevExpress'in varsayılan metni kullanılır.
    /// </summary>
    public class TurkceGridLocalizer : GridLocalizer
    {
        private static readonly Dictionary<GridStringId, string> Ceviriler = new()
        {
            // Gruplama alanı ve arama paneli
            { GridStringId.GridGroupPanelText, "Gruplamak için bir sütun başlığını buraya sürükleyin" },
            { GridStringId.FindControlFindButton, "Ara" },
            { GridStringId.FindControlClearButton, "Temizle" },
            { GridStringId.FindControlNextButton, "Sonraki" },
            { GridStringId.FindControlPrevButton, "Önceki" },
            { GridStringId.FindNullPrompt, "Aranacak metni girin..." },
            { GridStringId.NoSearchResults, "Aramayla eşleşen kayıt bulunamadı" },
            { GridStringId.GridNewRowText, "Yeni satır eklemek için buraya tıklayın" },

            // Sütun sağ tık menüsü
            { GridStringId.MenuColumnSortAscending, "Artan Sırala" },
            { GridStringId.MenuColumnSortDescending, "Azalan Sırala" },
            { GridStringId.MenuColumnClearSorting, "Sıralamayı Temizle" },
            { GridStringId.MenuColumnClearAllSorting, "Tüm Sıralamaları Temizle" },
            { GridStringId.MenuColumnGroup, "Bu Sütuna Göre Grupla" },
            { GridStringId.MenuColumnUnGroup, "Gruplamayı Kaldır" },
            { GridStringId.MenuColumnGroupBox, "Gruplama Alanını Göster" },
            { GridStringId.MenuColumnColumnCustomization, "Sütun Seçici" },
            { GridStringId.MenuColumnBestFit, "En İyi Sığdır" },
            { GridStringId.MenuColumnBestFitAllColumns, "Tüm Sütunları Sığdır" },
            { GridStringId.MenuColumnFilter, "Filtre" },
            { GridStringId.MenuColumnFilterEditor, "Filtre Düzenleyici..." },
            { GridStringId.MenuColumnClearFilter, "Filtreyi Temizle" },
            { GridStringId.MenuColumnShowColumn, "Sütunu Göster" },
            { GridStringId.MenuColumnRemoveColumn, "Sütunu Gizle" },
            { GridStringId.MenuColumnAutoFilterRowShow, "Otomatik Filtre Satırını Göster" },
            { GridStringId.MenuColumnAutoFilterRowHide, "Otomatik Filtre Satırını Gizle" },
            { GridStringId.MenuColumnFindFilterShow, "Arama Panelini Göster" },
            { GridStringId.MenuColumnFindFilterHide, "Arama Panelini Gizle" },
            { GridStringId.MenuColumnShowAutoFilter, "Otomatik Filtre Satırını Göster" },

            // Grup satırı menüsü
            { GridStringId.MenuGroupRowExpand, "Grubu Aç" },
            { GridStringId.MenuGroupRowCollapse, "Grubu Kapat" },
            { GridStringId.MenuGroupPanelFullExpand, "Tüm Grupları Aç" },
            { GridStringId.MenuGroupPanelFullCollapse, "Tüm Grupları Kapat" },
            { GridStringId.MenuGroupPanelClearGrouping, "Gruplamayı Temizle" },
            { GridStringId.MenuGroupPanelShow, "Gruplama Alanını Göster" },
            { GridStringId.MenuGroupPanelHide, "Gruplama Alanını Gizle" },

            // Alt bilgi (özet) menüsü
            { GridStringId.MenuFooterSum, "Toplam" },
            { GridStringId.MenuFooterMin, "En Küçük" },
            { GridStringId.MenuFooterMax, "En Büyük" },
            { GridStringId.MenuFooterCount, "Adet" },
            { GridStringId.MenuFooterAverage, "Ortalama" },
            { GridStringId.MenuFooterNone, "Yok" },

            // Filtre açılır listesi
            { GridStringId.PopupFilterAll, "(Tümü)" },
            { GridStringId.PopupFilterCustom, "(Özel)" },
            { GridStringId.PopupFilterBlanks, "(Boş olanlar)" },
            { GridStringId.PopupFilterNonBlanks, "(Boş olmayanlar)" },
            { GridStringId.FilterPanelCustomizeButton, "Filtreyi Düzenle" },

            // Özel filtre ve filtre düzenleyici pencereleri
            { GridStringId.CustomFilterDialogFormCaption, "Özel Otomatik Filtre" },
            { GridStringId.CustomFilterDialogCaption, "Şu koşula uyan satırları göster:" },
            { GridStringId.CustomFilterDialogRadioAnd, "VE" },
            { GridStringId.CustomFilterDialogRadioOr, "VEYA" },
            { GridStringId.CustomFilterDialogOkButton, "Tamam" },
            { GridStringId.CustomFilterDialogCancelButton, "İptal" },
            { GridStringId.CustomFilterDialogClearFilter, "Filtreyi Temizle" },
            { GridStringId.CustomFilterDialogEmptyValue, "(Boş)" },
            { GridStringId.FilterBuilderCaption, "Filtre Düzenleyici" },
            { GridStringId.FilterBuilderOkButton, "Tamam" },
            { GridStringId.FilterBuilderCancelButton, "İptal" },
            { GridStringId.FilterBuilderApplyButton, "Uygula" },

            // Sütun seçici penceresi ve genel pencere başlıkları
            { GridStringId.CustomizationCaption, "Sütun Seçici" },
            { GridStringId.CustomizationColumns, "Sütunlar" },
            { GridStringId.CustomizationFormColumnHint, "Sütunu tabloya geri eklemek için sürükleyin" },
            { GridStringId.WindowErrorCaption, "Hata" },
            { GridStringId.WindowWarningCaption, "Uyarı" },
        };

        // DevExpress her yazıyı bu metottan ister; çevirimiz varsa onu veririz
        public override string GetLocalizedString(GridStringId id)
        {
            return Ceviriler.TryGetValue(id, out string? metin)
                ? metin
                : base.GetLocalizedString(id);
        }
    }
}
