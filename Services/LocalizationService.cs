namespace ZeNoxXtreme.Services;

public static class LocalizationService
{
    public static readonly string[] SupportedLanguages =
    {
        "English",
        "Bangla (বাংলা)",
        "Arabic",
        "French",
        "German",
        "Spanish"
    };

    private static readonly Dictionary<string, Dictionary<string, string>> Strings = new()
    {
        ["English"] = new()
        {
            ["BannerSubtitle"] = "Manage your docks, shelves and desktop.",
            ["TabDocks"] = "Docks & Shelves",
            ["TabThemes"] = "Themes",
            ["TabAnimations"] = "Animations",
            ["TabItems"] = "Items & Widgets",
            ["TabTasks"] = "Tasks & Tray",
            ["TabGeneral"] = "General",
            ["TabAdvanced"] = "Advanced",
            ["TabAbout"] = "About",
            ["BtnNewDock"] = "Create New Dock",
            ["BtnDeleteDock"] = "Delete Dock",
            ["BtnProps"] = "Properties (Items)",
            ["BtnDupDock"] = "Duplicate Dock",
            ["BtnToggleShelf"] = "Toggle Shelf / Drawer",
            ["BtnLocate"] = "Locate Position",
            ["NoteImmediate"] = "Note: Changes made on this tab are applied immediately.",
            ["BtnExit"] = "Exit",
            ["BtnApply"] = "Apply",
            ["BtnOk"] = "OK",
            ["BtnCancel"] = "Cancel",
            ["LblLanguage"] = "Language:",
            ["BtnUpdates"] = "Check for Updates",
            ["LblColorize"] = "Colorize User Interface",
            ["LblSupport"] = "Developer & Support:"
        },
        ["Bangla (বাংলা)"] = new()
        {
            ["BannerSubtitle"] = "আপনার ডক, শেল্ফ এবং ডেস্কটপ কাস্টমাইজ করুন।",
            ["TabDocks"] = "ডক ও শেল্ফ",
            ["TabThemes"] = "থিম",
            ["TabAnimations"] = "অ্যানিমেশন",
            ["TabItems"] = "অ্যাপ ও উইজেট",
            ["TabTasks"] = "টাস্ক ও ট্রে",
            ["TabGeneral"] = "জেনারেল",
            ["TabAdvanced"] = "অ্যাডভান্সড",
            ["TabAbout"] = "সম্পর্কে (About)",
            ["BtnNewDock"] = "নতুন ডক তৈরি",
            ["BtnDeleteDock"] = "ডক ডিলিট",
            ["BtnProps"] = "প্রপার্টিজ (আইটেম)",
            ["BtnDupDock"] = "ডুপ্লিকেট ডক",
            ["BtnToggleShelf"] = "শেল্ফ / ড্রয়ার",
            ["BtnLocate"] = "পজিশন দেখুন",
            ["NoteImmediate"] = "নোট: এই ট্যাবের পরিবর্তনগুলো সাথে সাথেই কাজ করে।",
            ["BtnExit"] = "এক্সিট",
            ["BtnApply"] = "অ্যাপ্লাই",
            ["BtnOk"] = "ওকে",
            ["BtnCancel"] = "বাতিল",
            ["LblLanguage"] = "ভাষা (Language):",
            ["BtnUpdates"] = "আপডেট চেক করুন",
            ["LblColorize"] = "ইন্টারফেস কালার পরিবর্তন",
            ["LblSupport"] = "ডেভেলপার ও সাপোর্ট:"
        },
        ["Arabic"] = new()
        {
            ["BannerSubtitle"] = "إدارة الأشرطة والرفوف وسطح المكتب.",
            ["TabDocks"] = "الأشرطة والرفوف",
            ["TabThemes"] = "المظاهر",
            ["TabAnimations"] = "الحركات",
            ["TabItems"] = "التطبيقات والأدوات",
            ["TabTasks"] = "المهام",
            ["TabGeneral"] = "عام",
            ["TabAdvanced"] = "متقدم",
            ["TabAbout"] = "حول",
            ["BtnNewDock"] = "إنشاء شريط جديد",
            ["BtnDeleteDock"] = "حذف الشريط",
            ["BtnProps"] = "الخصائص",
            ["BtnDupDock"] = "تكرار الشريط",
            ["BtnToggleShelf"] = "تبديل الرف",
            ["BtnLocate"] = "تحديد الموقع",
            ["NoteImmediate"] = "ملاحظة: يتم تطبيق التغييرات فوراً.",
            ["BtnExit"] = "خروج",
            ["BtnApply"] = "تطبيق",
            ["BtnOk"] = "موافق",
            ["BtnCancel"] = "إلغاء",
            ["LblLanguage"] = "اللغة:",
            ["BtnUpdates"] = "التحقق من التحديثات",
            ["LblColorize"] = "تلوين الواجهة",
            ["LblSupport"] = "المطور والدعم:"
        },
        ["French"] = new()
        {
            ["BannerSubtitle"] = "Gérez vos docks, étagères et bureau.",
            ["TabDocks"] = "Docks & Étagères",
            ["TabThemes"] = "Thèmes",
            ["TabAnimations"] = "Animations",
            ["TabItems"] = "Apps & Widgets",
            ["TabTasks"] = "Tâches",
            ["TabGeneral"] = "Général",
            ["TabAdvanced"] = "Avancé",
            ["TabAbout"] = "À propos",
            ["BtnNewDock"] = "Nouveau Dock",
            ["BtnDeleteDock"] = "Supprimer",
            ["BtnProps"] = "Propriétés",
            ["BtnDupDock"] = "Dupliquer",
            ["BtnToggleShelf"] = "Étagère / Tiroir",
            ["BtnLocate"] = "Localiser",
            ["NoteImmediate"] = "Note : Les modifications sont appliquées immédiatement.",
            ["BtnExit"] = "Quitter",
            ["BtnApply"] = "Appliquer",
            ["BtnOk"] = "OK",
            ["BtnCancel"] = "Annuler",
            ["LblLanguage"] = "Langue :",
            ["BtnUpdates"] = "Vérifier les mises à jour",
            ["LblColorize"] = "Coloriser l'interface",
            ["LblSupport"] = "Développeur & Support :"
        },
        ["German"] = new()
        {
            ["BannerSubtitle"] = "Verwalten Sie Ihre Docks, Regale und Ihren Desktop.",
            ["TabDocks"] = "Docks & Regale",
            ["TabThemes"] = "Designs",
            ["TabAnimations"] = "Animationen",
            ["TabItems"] = "Apps & Widgets",
            ["TabTasks"] = "Aufgaben",
            ["TabGeneral"] = "Allgemein",
            ["TabAdvanced"] = "Erweitert",
            ["TabAbout"] = "Über",
            ["BtnNewDock"] = "Neues Dock",
            ["BtnDeleteDock"] = "Löschen",
            ["BtnProps"] = "Eigenschaften",
            ["BtnDupDock"] = "Duplizieren",
            ["BtnToggleShelf"] = "Regal / Schublade",
            ["BtnLocate"] = "Position zeigen",
            ["NoteImmediate"] = "Hinweis: Änderungen werden sofort übernommen.",
            ["BtnExit"] = "Beenden",
            ["BtnApply"] = "Übernehmen",
            ["BtnOk"] = "OK",
            ["BtnCancel"] = "Abbrechen",
            ["LblLanguage"] = "Sprache:",
            ["BtnUpdates"] = "Nach Updates suchen",
            ["LblColorize"] = "Oberfläche einfärben",
            ["LblSupport"] = "Entwickler & Support:"
        },
        ["Spanish"] = new()
        {
            ["BannerSubtitle"] = "Administra tus docks, estantes y escritorio.",
            ["TabDocks"] = "Docks y Estantes",
            ["TabThemes"] = "Temas",
            ["TabAnimations"] = "Animaciones",
            ["TabItems"] = "Apps y Widgets",
            ["TabTasks"] = "Tareas",
            ["TabGeneral"] = "General",
            ["TabAdvanced"] = "Avanzado",
            ["TabAbout"] = "Acerca de",
            ["BtnNewDock"] = "Nuevo Dock",
            ["BtnDeleteDock"] = "Eliminar Dock",
            ["BtnProps"] = "Propiedades",
            ["BtnDupDock"] = "Duplicar Dock",
            ["BtnToggleShelf"] = "Estante / Cajón",
            ["BtnLocate"] = "Ubicar Posición",
            ["NoteImmediate"] = "Nota: Los cambios se aplican inmediatamente.",
            ["BtnExit"] = "Salir",
            ["BtnApply"] = "Aplicar",
            ["BtnOk"] = "Aceptar",
            ["BtnCancel"] = "Cancelar",
            ["LblLanguage"] = "Idioma:",
            ["BtnUpdates"] = "Buscar actualizaciones",
            ["LblColorize"] = "Colorear interfaz",
            ["LblSupport"] = "Desarrollador y Soporte:"
        }
    };

    public static string T(string lang, string key)
    {
        if (Strings.TryGetValue(lang, out var dict) && dict.TryGetValue(key, out var val))
            return val;
        return Strings["English"].TryGetValue(key, out var def) ? def : key;
    }
}
