using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// All in-game texts. One row per key, one column per <see cref="Language"/>, in enum order:
    /// German, English, French, Italian, Spanish, Japanese, Chinese (simplified), Korean, Russian.
    /// Unity rich text tags such as &lt;size=20&gt; are allowed. {0} is a placeholder for <see cref="Localization.Format"/>.
    /// A row with fewer columns falls back to German for the missing languages (the EditMode test flags it).
    /// </summary>
    public static class StringTable
    {
        static readonly Dictionary<string, string[]> Rows = new Dictionary<string, string[]>
        {
            // ---------- Main menu ----------
            ["menu.start"] = new[] {
                "RENNEN STARTEN", "START RACE", "LANCER LA COURSE", "INIZIA GARA", "INICIAR CARRERA",
                "レース開始", "开始比赛", "레이스 시작", "НАЧАТЬ ГОНКУ" },
            ["menu.options"] = new[] {
                "OPTIONEN", "OPTIONS", "OPTIONS", "OPZIONI", "OPCIONES",
                "オプション", "选项", "옵션", "НАСТРОЙКИ" },
            ["menu.quit"] = new[] {
                "BEENDEN", "QUIT", "QUITTER", "ESCI", "SALIR",
                "終了", "退出", "종료", "ВЫХОД" },
            ["menu.hint"] = new[] {
                "Mit dem Controller zielen und Trigger drücken  ·  Desktop: Maus",
                "Point with a controller and pull the trigger  ·  Desktop: mouse",
                "Visez avec la manette et appuyez sur la gâchette  ·  PC : souris",
                "Punta con il controller e premi il grilletto  ·  Desktop: mouse",
                "Apunta con el mando y pulsa el gatillo  ·  Escritorio: ratón",
                "コントローラーで狙ってトリガーを引く  ·  デスクトップ: マウス",
                "用手柄瞄准并扣动扳机  ·  桌面：鼠标",
                "컨트롤러로 조준하고 트리거를 당기세요  ·  데스크톱: 마우스",
                "Наведите контроллер и нажмите курок  ·  ПК: мышь" },

            // ---------- Options ----------
            ["options.title"] = new[] {
                "OPTIONEN", "OPTIONS", "OPTIONS", "OPZIONI", "OPCIONES",
                "オプション", "选项", "옵션", "НАСТРОЙКИ" },
            ["options.language"] = new[] {
                "SPRACHE", "LANGUAGE", "LANGUE", "LINGUA", "IDIOMA",
                "言語", "语言", "언어", "ЯЗЫК" },
            ["options.back"] = new[] {
                "ZURÜCK", "BACK", "RETOUR", "INDIETRO", "VOLVER",
                "戻る", "返回", "뒤로", "НАЗАД" },
            ["options.cadence"] = new[] {
                "TRITTFREQUENZ-SENSOR", "CADENCE SENSOR", "CAPTEUR DE CADENCE", "SENSORE DI CADENZA", "SENSOR DE CADENCIA",
                "ケイデンスセンサー", "踏频传感器", "케이던스 센서", "ДАТЧИК КАДЕНСА" },
            ["options.cadence.on"] = new[] {
                "SENSOR: AN", "SENSOR: ON", "CAPTEUR : ACTIVÉ", "SENSORE: ON", "SENSOR: ACTIVADO",
                "センサー: オン", "传感器：开", "센서: 켜짐", "ДАТЧИК: ВКЛ" },
            ["options.cadence.off"] = new[] {
                "SENSOR: AUS", "SENSOR: OFF", "CAPTEUR : DÉSACTIVÉ", "SENSORE: OFF", "SENSOR: DESACTIVADO",
                "センサー: オフ", "传感器：关", "센서: 꺼짐", "ДАТЧИК: ВЫКЛ" },
            ["options.cadence.search"] = new[] {
                "NEU SUCHEN", "SEARCH AGAIN", "RECHERCHER", "CERCA DI NUOVO", "BUSCAR DE NUEVO",
                "再検索", "重新搜索", "다시 검색", "ИСКАТЬ СНОВА" },

            // ---------- Cadence sensor status (options page) ----------
            ["cadence.off"] = new[] {
                "Aus  ·  Gas gibst du mit dem rechten Trigger",
                "Off  ·  the right trigger is your throttle",
                "Désactivé  ·  la gâchette droite sert d'accélérateur",
                "Spento  ·  il grilletto destro è l'acceleratore",
                "Desactivado  ·  el gatillo derecho es el acelerador",
                "オフ  ·  右トリガーでアクセル",
                "关闭  ·  右扳机为油门",
                "꺼짐  ·  오른쪽 트리거가 가속",
                "Выкл.  ·  газ — правый курок" },
            ["cadence.unsupported"] = new[] {
                "Auf diesem Gerät nicht verfügbar (nur Quest)",
                "Not available on this device (Quest only)",
                "Non disponible sur cet appareil (Quest uniquement)",
                "Non disponibile su questo dispositivo (solo Quest)",
                "No disponible en este dispositivo (solo Quest)",
                "このデバイスでは使用できません（Quest のみ）",
                "此设备不支持（仅限 Quest）",
                "이 기기에서는 사용할 수 없습니다 (Quest 전용)",
                "Недоступно на этом устройстве (только Quest)" },
            ["cadence.permission"] = new[] {
                "Bluetooth-Berechtigung fehlt  ·  Quest-Einstellungen > Apps",
                "Bluetooth permission missing  ·  Quest settings > Apps",
                "Autorisation Bluetooth manquante  ·  Paramètres Quest > Applications",
                "Permesso Bluetooth mancante  ·  Impostazioni Quest > App",
                "Falta el permiso de Bluetooth  ·  Ajustes de Quest > Aplicaciones",
                "Bluetooth の権限がありません  ·  Quest の設定 > アプリ",
                "缺少蓝牙权限  ·  Quest 设置 > 应用",
                "블루투스 권한이 없습니다  ·  Quest 설정 > 앱",
                "Нет разрешения Bluetooth  ·  Настройки Quest > Приложения" },
            ["cadence.bluetoothoff"] = new[] {
                "Bluetooth ist ausgeschaltet", "Bluetooth is switched off", "Le Bluetooth est désactivé",
                "Il Bluetooth è spento", "El Bluetooth está desactivado",
                "Bluetooth がオフです", "蓝牙已关闭", "블루투스가 꺼져 있습니다", "Bluetooth выключен" },
            ["cadence.searching"] = new[] {
                "Suche …  {0} Bluetooth-Geräte in Reichweite  ·  VZfit schliessen und treten",
                "Searching …  {0} Bluetooth devices in range  ·  close VZfit and pedal",
                "Recherche …  {0} appareils Bluetooth à portée  ·  fermez VZfit et pédalez",
                "Ricerca …  {0} dispositivi Bluetooth nel raggio  ·  chiudi VZfit e pedala",
                "Buscando …  {0} dispositivos Bluetooth al alcance  ·  cierra VZfit y pedalea",
                "検索中 …  範囲内の Bluetooth デバイス: {0}  ·  VZfit を閉じてペダルをこいでください",
                "搜索中 …  范围内有 {0} 个蓝牙设备  ·  请关闭 VZfit 并踩踏板",
                "검색 중 …  범위 내 블루투스 기기 {0}개  ·  VZfit을 닫고 페달을 돌리세요",
                "Поиск …  Bluetooth-устройств рядом: {0}  ·  закройте VZfit и крутите педали" },
            ["cadence.unknown"] = new[] {
                "{0}: unbekanntes Protokoll  ·  Daten werden aufgezeichnet",
                "{0}: unknown protocol  ·  recording its data",
                "{0} : protocole inconnu  ·  enregistrement des données",
                "{0}: protocollo sconosciuto  ·  registrazione dei dati",
                "{0}: protocolo desconocido  ·  grabando sus datos",
                "{0}: 不明なプロトコル  ·  データを記録中",
                "{0}：未知协议  ·  正在记录数据",
                "{0}: 알 수 없는 프로토콜  ·  데이터 기록 중",
                "{0}: неизвестный протокол  ·  данные записываются" },
            ["cadence.devices"] = new[] {
                "Gefundene Geräte (auswählen zum Verbinden)",
                "Devices found (select one to connect)",
                "Appareils trouvés (sélectionnez-en un pour vous connecter)",
                "Dispositivi trovati (selezionane uno per connetterti)",
                "Dispositivos encontrados (elige uno para conectar)",
                "見つかったデバイス（選択して接続）",
                "已找到的设备（选择一个进行连接）",
                "찾은 기기 (선택하여 연결)",
                "Найденные устройства (выберите для подключения)" },
            ["cadence.device.csc"] = new[] {
                "{0}  ·  Trittfrequenz", "{0}  ·  cadence", "{0}  ·  cadence", "{0}  ·  cadenza", "{0}  ·  cadencia",
                "{0}  ·  ケイデンス", "{0}  ·  踏频", "{0}  ·  케이던스", "{0}  ·  каденс" },
            ["cadence.zero"] = new[] {
                "SCHUB AB {0} U/MIN", "THRUST FROM {0} RPM", "POUSSÉE DÈS {0} TR/MIN", "SPINTA DA {0} GIRI/MIN", "EMPUJE DESDE {0} RPM",
                "{0} RPM から推力", "{0} 转/分起推进", "{0} RPM부터 추진", "ТЯГА ОТ {0} ОБ/МИН" },
            ["cadence.full"] = new[] {
                "VOLLGAS BEI {0} U/MIN", "FULL THROTTLE AT {0} RPM", "PLEINS GAZ À {0} TR/MIN", "TUTTO GAS A {0} GIRI/MIN", "A FONDO A {0} RPM",
                "{0} RPM でフルスロットル", "{0} 转/分全速", "{0} RPM에서 풀 스로틀", "ПОЛНЫЙ ГАЗ ПРИ {0} ОБ/МИН" },
            ["cadence.connecting"] = new[] {
                "Verbinde mit {0} …", "Connecting to {0} …", "Connexion à {0} …", "Connessione a {0} …", "Conectando con {0} …",
                "{0} に接続中 …", "正在连接 {0} …", "{0}에 연결 중 …", "Подключение к {0} …" },
            ["cadence.connected"] = new[] {
                "Verbunden: {0}  ·  {1} U/min", "Connected: {0}  ·  {1} rpm", "Connecté : {0}  ·  {1} tr/min",
                "Connesso: {0}  ·  {1} giri/min", "Conectado: {0}  ·  {1} rpm",
                "接続済み: {0}  ·  {1} rpm", "已连接：{0}  ·  {1} 转/分", "연결됨: {0}  ·  {1} rpm", "Подключено: {0}  ·  {1} об/мин" },

            // ---------- Cockpit HUD (cadence) ----------
            ["hud.cadence"] = new[] {
                "{0} U/min", "{0} rpm", "{0} tr/min", "{0} giri/min", "{0} rpm",
                "{0} rpm", "{0} 转/分", "{0} rpm", "{0} об/мин" },

            // ---------- Cockpit HUD ----------
            ["hud.lap"] = new[] {
                "Runde {0}", "Lap {0}", "Tour {0}", "Giro {0}", "Vuelta {0}",
                "ラップ {0}", "第 {0} 圈", "랩 {0}", "Круг {0}" },
            ["hud.last"] = new[] {
                "Letzte", "Last", "Dernier", "Ultimo", "Última",
                "前回", "上圈", "이전", "Посл." },
            // {0} = own position, {1} = number of bikes in the race
            ["hud.position"] = new[] {
                "Platz {0}/{1}", "Pos {0}/{1}", "Pos. {0}/{1}", "Pos. {0}/{1}", "Pos. {0}/{1}",
                "{0}位/{1}", "第 {0}/{1} 名", "{0}위/{1}", "Место {0}/{1}" },
            ["hud.best"] = new[] {
                "Beste", "Best", "Meilleur", "Migliore", "Mejor",
                "ベスト", "最佳", "최고", "Лучший" },
            ["hud.hint.vr"] = new[] {
                "A: zentrieren   X: zurücksetzen   Menütaste: Hauptmenü",
                "A: recenter   X: reset   Menu button: main menu",
                "A : recentrer   X : réinitialiser   Bouton menu : menu principal",
                "A: ricentra   X: reset   Tasto menu: menu principale",
                "A: recentrar   X: reiniciar   Botón menú: menú principal",
                "A: リセンター   X: リセット   メニューボタン: メインメニュー",
                "A：重新居中   X：重置   菜单键：主菜单",
                "A: 재정렬   X: 리셋   메뉴 버튼: 메인 메뉴",
                "A: центрировать   X: сброс   Кнопка меню: главное меню" },
            // Keys are physical positions (WASD on a US keyboard = ZQSD on a French AZERTY keyboard)
            ["hud.hint.desktop"] = new[] {
                "WASD/Pfeile   Leertaste: ducken   R: zurück   Esc: Menü",
                "WASD/Arrows   Space: tuck   R: reset   Esc: menu",
                "ZQSD/Flèches   Espace : se baisser   R : réinitialiser   Échap : menu",
                "WASD/Frecce   Spazio: abbassati   R: reset   Esc: menu",
                "WASD/Flechas   Espacio: agacharse   R: reiniciar   Esc: menú",
                "WASD/矢印キー   スペース: 伏せる   R: リセット   Esc: メニュー",
                "WASD/方向键   空格：俯身   R：重置   Esc：菜单",
                "WASD/방향키   스페이스: 숙이기   R: 리셋   Esc: 메뉴",
                "WASD/Стрелки   Пробел: пригнуться   R: сброс   Esc: меню" },
        };

        /// <summary>Text for key and language, or null if the key does not exist.</summary>
        public static string Lookup(string key, Language language)
        {
            if (key == null || !Rows.TryGetValue(key, out string[] row)) return null;
            int i = (int)language;
            return i < row.Length ? row[i] : row[0];
        }

        /// <summary>All keys (used by the EditMode test that checks every row is complete).</summary>
        public static IEnumerable<string> Keys => Rows.Keys;

        /// <summary>Number of translations in a row.</summary>
        public static int ColumnCount(string key) => Rows.TryGetValue(key, out string[] row) ? row.Length : 0;
    }
}
