using System;
using UnityEngine;
using UnityEngine.UI;
public static class L10n
{
    public static bool English=>PlayerPrefs.GetInt("StockRacing.Language",Application.systemLanguage==SystemLanguage.English?1:0)==1;
    public static void SetEnglish(bool value){PlayerPrefs.SetInt("StockRacing.Language",value?1:0);PlayerPrefs.Save();}
    static readonly string[,] pairs={{"ЛИЧНЫЕ РЕКОРДЫ","PERSONAL BESTS"},{"РЕКОРДЫ","RECORDS"},{"ПОМОЩЬ В ДРАФТЕ","DRAFT STEERING ASSIST"},{"ВЫБЕРИ ВРЕМЯ ИЛИ ПУСТУЮ ЯЧЕЙКУ, ЧТОБЫ НАСТРОИТЬ ЗАЕЗД","TAP ANY TIME OR EMPTY CELL TO SET UP A RUN"},{"ВЫХОД","EXIT"},{"ВЫЙТИ ИЗ ИГРЫ?","QUIT GAME?"},{"ВЫБРАТЬ","SELECT"},{"НАЧАТЬ ГОНКУ","START RACE"},{"ГАРАЖ","GARAGE"},{"ЦВЕТ КУЗОВА","BODY COLOR"},{"ЗАВОДСКОЙ","FACTORY"},{"НИКНЕЙМ","NICKNAME"},{"СКОРОСТЬ РУЛЯ","STEERING RATE"},{"ПОЗИЦИЯ","POSITION"},{"СОПЕРНИКИ","RIVALS"},{"ОБОРОТЫ","RPM"},{"ЗВУК И СИСТЕМА","AUDIO & SYSTEM"},{"ИНТЕРФЕЙС","HUD"},{"МЁРТВАЯ ЗОНА","TILT DEADZONE"},{"КНОПКИ","BUTTONS"},{"КАЧЕСТВО","QUALITY"},{"МАСШТАБ РЕНДЕРА","RENDER SCALE"},{"ДАЛЬНОСТЬ","DRAW DISTANCE"},{"ДЫМ И ЧАСТИЦЫ","SMOKE & PARTICLES"},{"ВИД ПО УМОЛЧАНИЮ","DEFAULT VIEW"},{"ДВИЖЕНИЕ КАМЕРЫ","CAMERA MOTION"},{"ФИКС.","FIXED"},{"ДИНАМИКА","DYNAMIC"},{"КАБИНА","COCKPIT"},{"КАПОТ","HOOD"},{"МИНИКАРТА","MINIMAP"},{"ФОРМА КАРТЫ","MAP SHAPE"},{"МАСШТАБ КАРТЫ","MAP ZOOM"},{"КРУГ","CIRCLE"},{"КВАДРАТ","SQUARE"},{"БЛИЗКО","CLOSE"},{"ОБЫЧНЫЙ","NORMAL"},{"ДАЛЕКО","WIDE"},{"СКОРОСТЬ","SPEED"},{"ДВИГАТЕЛЬ","ENGINE"},{"КОРОБКА ПЕРЕДАЧ","GEARBOX"},{"ШИНЫ","TIRES"},{"ОКРУЖЕНИЕ","AMBIENCE"},{"ИНДИКАТОР ДРАФТА","DRAFT INDICATOR"},{"ТОЛЧОК В БАМПЕР!","BUMP DRAFT!"},{"СЛИНГШОТ!","SLINGSHOT!"},{"МУЗЫКА","MUSIC"},{"ОБЩАЯ","MASTER"},
        {"ПЕРЕТАЩИ КНОПКУ · ИЗМЕНИ ЕЁ РАЗМЕР","DRAG A BUTTON · RESIZE"},{"Выбери кнопку на экране","Select a button"},{"СБРОСИТЬ","RESET"},{"РУЛЬ ВЛЕВО","STEER LEFT"},{"РУЛЬ ВПРАВО","STEER RIGHT"},{"ПЕРЕДАЧА","GEAR"},{"СЦЕПЛ.","CLUTCH"},
        {"ПОМОЩНИКИ","DRIVER AIDS"},{"ЧУВСТВИТЕЛЬНОСТЬ","SENSITIVITY"},{"СЛИПСТРИМ","DRAFTING"},{"ВПРИТИРКУ","NEAR MISS"},
        {"НАСТРОЙКИ","SETTINGS"},{"УПРАВЛЕНИЕ","CONTROLS"},{"ПРОДОЛЖИТЬ","RESUME"},{"ГРОМКОСТЬ","VOLUME"},{"СЛОЖНОСТЬ","DIFFICULTY"},{"СРЕДНЯЯ","MEDIUM"},{"СРЕДНИЙ","MEDIUM"},{"МИНИМУМ","LOW"},{"УЛЬТРА","ULTRA"},
        {"СЛОЖНЫЙ","HARD"},{"ЛЁГКИЙ","EASY"},{"ХАРДКОР","HARDCORE"},{"РАСКЛАДКА","LAYOUT"},{"КЛАВИШИ","KEYS"},{"ПОМОЩЬ","HELP"},
        {"ГОНКА","RACE"},{"ПРИЗРАК","GHOST"},{"КРУГИ","LAPS"},{"ТРАССА","TRACK"},{"ГРАФИКА","GRAPHICS"},{"ЗАГРУЗКА","LOADING"},{"НА СТАРТ","GET READY"},{"К ЛИНИИ","TO THE LINE"},{"НА ТРАССЕ","RACING"},{"СХОД","DNF"},
        {"В МЕНЮ","MAIN MENU"},{"ЗАНОВО","RESTART"},{"ЕЩЁ РАЗ","RACE AGAIN"},{"ДАЛЕЕ","NEXT RACE"},{"НАЗАД","BACK"},{"ПАУЗА","PAUSED"},{"ФИНИШ","FINISH"},{"ПОБЕДИТЕЛЬ:","WINNER:"},{"ЛИДЕР:","LEADER:"},{"СОПЕРНИК","RIVAL"},{"Соперник","Rival"},{"ВЫ","YOU"},
        {"СТРЕЛКИ","ARROWS"},{"НАКЛОН","TILT"},{"КАЛИБРОВКА","RECENTER"},{"ВИБРАЦИЯ","HAPTICS"},{"ОКРАСКА","LIVERY"},{"НОМЕР","NUMBER"},{"ЯЗЫК","LANGUAGE"},
        {"СИНИЙ","BLUE"},{"КРАСНЫЙ","RED"},{"БИРЮЗОВЫЙ","TEAL"},{"ЖЁЛТЫЙ","YELLOW"},{"ЧЁРНЫЙ","BLACK"},
        {"РУЧНИК","HANDBRAKE"},{"СЦЕПЛЕНИЕ","CLUTCH"},{"ПЕРЕДАЧИ","GEARS"},{"КОРОБКА","GEARBOX"},{"ПЕДАЛИ","PEDALS"},{"СПРАВА","RIGHT"},{"СЛЕВА","LEFT"},{"КАМЕРА","CAMERA"},{"ТОРМОЗ","BRAKE"},{"ГАЗ","THROTTLE"},{"РУЛЬ","STEERING"},{"ЛАУНЧ","LAUNCH"},{"СТАРТ","START"},{"КМ/Ч","KM/H"},{"ВЫКЛ","OFF"},{"ВКЛ","ON"},
        {"Нажми кнопку, перетащи и измени размер.","Select a button, drag and resize."},{"СБРОС","RESET"},{"ГОТОВО","DONE"},{"РАЗМЕР","SIZE"}
    };
    static int[] order;
    public static string T(string value)
    {
        if(!English || string.IsNullOrEmpty(value))return value;if(value=="РУЛЬ")return "WHEEL";if(value=="М")return "M";
        bool containsCyrillic = false;
        foreach (char c in value) if (c >= '\u0400' && c <= '\u04ff') { containsCyrillic = true; break; }
        if (!containsCyrillic) return value;
        if(order==null){order=new int[pairs.GetLength(0)];for(int i=0;i<order.Length;i++)order[i]=i;Array.Sort(order,(a,b)=>pairs[b,0].Length.CompareTo(pairs[a,0].Length));}
        foreach(int i in order)value=value.Replace(pairs[i,0],pairs[i,1]);return value;
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot(){var go=new GameObject("Localization");UnityEngine.Object.DontDestroyOnLoad(go);go.AddComponent<LocalizationScan>();}
}
public sealed class LocalizedText:MonoBehaviour
{
    Text label;
    string source, rendered;
    bool lastEnglish;
    public bool UserContent;
    void LateUpdate()
    {
        if (!label) label = GetComponent<Text>();
        if (!label || UserContent) return;
        bool english = L10n.English;
        if (label.text == rendered && english == lastEnglish) return;
        if (label.text != rendered) source = label.text;
        lastEnglish = english;
        rendered = L10n.T(source);
        if (label.text != rendered) label.text = rendered;
    }
}
public sealed class LocalizationScan:MonoBehaviour
{
    float next;
    void Update(){if(Time.unscaledTime<next)return;next=Time.unscaledTime+.25f;foreach(var text in FindObjectsByType<Text>())if(!text.GetComponent<LocalizedText>())text.gameObject.AddComponent<LocalizedText>();}
}

