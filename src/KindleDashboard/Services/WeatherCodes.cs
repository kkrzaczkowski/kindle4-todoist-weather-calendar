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
}
