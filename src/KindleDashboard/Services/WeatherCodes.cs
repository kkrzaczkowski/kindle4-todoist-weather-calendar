namespace KindleDashboard.Services;

internal static class WeatherCodes
{
    public static string ToPolishLabel(int code) => code switch
    {
        0 => "Bezchmurnie",
        1 => "Przeważnie bezchmurnie",
        2 => "Częściowe zachmurzenie",
        3 => "Pochmurno",
        45 => "Mgła",
        48 => "Mgła osadzająca szadź",
        51 => "Lekka mżawka",
        53 => "Umiarkowana mżawka",
        55 => "Gęsta mżawka",
        56 => "Lekka marznąca mżawka",
        57 => "Gęsta marznąca mżawka",
        61 => "Słaby deszcz",
        63 => "Umiarkowany deszcz",
        65 => "Ulewny deszcz",
        66 => "Słaby marznący deszcz",
        67 => "Silny marznący deszcz",
        71 => "Słabe opady śniegu",
        73 => "Umiarkowane opady śniegu",
        75 => "Intensywne opady śniegu",
        77 => "Ziarnisty śnieg",
        80 => "Słabe przelotne opady",
        81 => "Umiarkowane przelotne opady",
        82 => "Gwałtowne ulewy",
        85 => "Słabe przelotne opady śniegu",
        86 => "Intensywne przelotne opady śniegu",
        95 => "Burza",
        96 => "Burza z lekkim gradem",
        97 => "Silna burza",
        99 => "Burza z silnym gradem",
        _ => "Warunki nieznane"
    };

    public static WeatherIconKind ToIcon(int code) => code switch
    {
        0 or 1 => WeatherIconKind.Sun,
        2 => WeatherIconKind.PartlyCloudy,
        3 => WeatherIconKind.Cloud,
        45 or 48 => WeatherIconKind.Fog,
        51 or 53 or 55 or 56 or 57 => WeatherIconKind.Drizzle,
        61 or 63 or 65 or 66 or 67 or 80 or 81 or 82 => WeatherIconKind.Rain,
        71 or 73 or 75 or 77 or 85 or 86 => WeatherIconKind.Snow,
        95 or 96 or 97 or 99 => WeatherIconKind.Storm,
        _ => WeatherIconKind.Fallback
    };
}

internal enum WeatherIconKind
{
    Sun,
    PartlyCloudy,
    Cloud,
    Rain,
    Drizzle,
    Snow,
    Storm,
    Fog,
    Fallback
}
