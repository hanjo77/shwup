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
            ["options.laps"] = new[] {
                "RUNDEN: {0}", "LAPS: {0}", "TOURS : {0}", "GIRI: {0}", "VUELTAS: {0}",
                "周回数: {0}", "圈数：{0}", "랩 수: {0}", "КРУГОВ: {0}" },
            ["options.cadence"] = new[] {
                "TRITTFREQUENZ-SENSOR", "CADENCE SENSOR", "CAPTEUR DE CADENCE", "SENSORE DI CADENZA", "SENSOR DE CADENCIA",
                "ケイデンスセンサー", "踏频传感器", "케이던스 센서", "ДАТЧИК КАДЕНСА" },
            ["options.cadence.on"] = new[] {
                "SENSOR: AN", "SENSOR: ON", "CAPTEUR : ACTIVÉ", "SENSORE: ON", "SENSOR: ACTIVADO",
                "センサー: オン", "传感器：开", "센서: 켜짐", "ДАТЧИК: ВКЛ" },
            ["options.cadence.off"] = new[] {
                "SENSOR: AUS", "SENSOR: OFF", "CAPTEUR : DÉSACTIVÉ", "SENSORE: OFF", "SENSOR: DESACTIVADO",
                "センサー: オフ", "传感器：关", "센서: 꺼짐", "ДАТЧИК: ВЫКЛ" },
            ["options.body.on"] = new[] {
                "MEIN KÖRPER: AN", "MY BODY: ON", "MON CORPS : ACTIVÉ", "IL MIO CORPO: ON", "MI CUERPO: ACTIVADO",
                "自分の体: オン", "我的身体：开", "내 몸: 켜짐", "МОЁ ТЕЛО: ВКЛ" },
            ["options.body.off"] = new[] {
                "MEIN KÖRPER: AUS", "MY BODY: OFF", "MON CORPS : DÉSACTIVÉ", "IL MIO CORPO: OFF", "MI CUERPO: DESACTIVADO",
                "自分の体: オフ", "我的身体：关", "내 몸: 꺼짐", "МОЁ ТЕЛО: ВЫКЛ" },
            // Hit camera shake, off by default (comfort)
            ["options.shake.on"] = new[] {
                "KAMERA-WACKELN: AN", "CAMERA SHAKE: ON", "SECOUSSES CAMÉRA : OUI", "SCOSSE CAMERA: ON", "TEMBLOR DE CÁMARA: SÍ",
                "カメラの揺れ: オン", "镜头震动：开", "카메라 흔들림: 켜짐", "ТРЯСКА КАМЕРЫ: ВКЛ" },
            ["options.shake.off"] = new[] {
                "KAMERA-WACKELN: AUS", "CAMERA SHAKE: OFF", "SECOUSSES CAMÉRA : NON", "SCOSSE CAMERA: OFF", "TEMBLOR DE CÁMARA: NO",
                "カメラの揺れ: オフ", "镜头震动：关", "카메라 흔들림: 꺼짐", "ТРЯСКА КАМЕРЫ: ВЫКЛ" },
            ["options.headlights.on"] = new[] {
                "SCHEINWERFER: AN", "HEADLIGHTS: ON", "PHARES : OUI", "FARI: ON", "FAROS: SÍ",
                "ヘッドライト: オン", "前灯：开", "헤드라이트: 켜짐", "ФАРЫ: ВКЛ" },
            ["options.headlights.off"] = new[] {
                "SCHEINWERFER: AUS", "HEADLIGHTS: OFF", "PHARES : NON", "FARI: OFF", "FAROS: NO",
                "ヘッドライト: オフ", "前灯：关", "헤드라이트: 꺼짐", "ФАРЫ: ВЫКЛ" },
            ["options.taillights.on"] = new[] {
                "RÜCKLICHTER: AN", "TAIL LIGHTS: ON", "FEUX ARRIÈRE : OUI", "LUCI POSTERIORI: ON", "LUCES TRASERAS: SÍ",
                "テールライト: オン", "尾灯：开", "후미등: 켜짐", "ЗАДНИЕ ОГНИ: ВКЛ" },
            ["options.taillights.off"] = new[] {
                "RÜCKLICHTER: AUS", "TAIL LIGHTS: OFF", "FEUX ARRIÈRE : NON", "LUCI POSTERIORI: OFF", "LUCES TRASERAS: NO",
                "テールライト: オフ", "尾灯：关", "후미등: 꺼짐", "ЗАДНИЕ ОГНИ: ВЫКЛ" },
            // {0} = volume in percent
            ["options.music"] = new[] {
                "MUSIK: {0} %", "MUSIC: {0} %", "MUSIQUE : {0} %", "MUSICA: {0} %", "MÚSICA: {0} %",
                "音楽: {0}%", "音乐：{0}%", "음악: {0}%", "МУЗЫКА: {0} %" },
            ["options.effects"] = new[] {
                "EFFEKTE: {0} %", "EFFECTS: {0} %", "EFFETS : {0} %", "EFFETTI: {0} %", "EFECTOS: {0} %",
                "効果音: {0}%", "音效：{0}%", "효과음: {0}%", "ЭФФЕКТЫ: {0} %" },
            // Tabs of the options page
            ["options.tab.general"] = new[] {
                "ALLGEMEIN", "GENERAL", "GÉNÉRAL", "GENERALE", "GENERAL",
                "一般", "通用", "일반", "ОБЩИЕ" },
            ["options.tab.controls"] = new[] {
                "STEUERUNG", "CONTROLS", "COMMANDES", "COMANDI", "CONTROLES",
                "操作", "操控", "조작", "УПРАВЛЕНИЕ" },
            // VR / desktop lean steering (Options > Controls). {0} = mode
            ["options.lean.mode"] = new[] {
                "LENKEN: {0}", "STEERING: {0}", "DIRECTION : {0}", "STERZO: {0}", "DIRECCIÓN: {0}",
                "操作: {0}", "转向：{0}", "조향: {0}", "РУЛЕНИЕ: {0}" },
            ["options.lean.mode.lean"] = new[] {
                "NEIGEN", "LEAN", "INCLINAISON", "INCLINAZIONE", "INCLINACIÓN",
                "体を傾ける", "倾身", "몸 기울이기", "НАКЛОН" },
            ["options.lean.mode.stick"] = new[] {
                "STICK", "STICK", "STICK", "STICK", "STICK",
                "スティック", "摇杆", "스틱", "СТИК" },
            ["options.lean.mode.both"] = new[] {
                "NEIGEN + STICK", "LEAN + STICK", "INCLINAISON + STICK", "INCLINAZIONE + STICK", "INCLINACIÓN + STICK",
                "傾き + スティック", "倾身 + 摇杆", "기울이기 + 스틱", "НАКЛОН + СТИК" },
            // {0} = sideways lean of the head (cm) for full steering; head tilt adds to it
            ["options.lean.cm"] = new[] {
                "LEHNEN: VOLL BEI {0} CM", "LEAN: FULL AT {0} CM", "INCLINAISON : MAX À {0} CM", "INCLINAZIONE: MAX A {0} CM", "INCLINACIÓN: MÁX. A {0} CM",
                "体の傾き: {0} CMで最大", "倾身：{0} CM 满舵", "몸 기울기: {0} CM에서 최대", "НАКЛОН: МАКС. ПРИ {0} СМ" },
            ["options.lean.cm.off"] = new[] {
                "LEHNEN: AUS", "LEAN: OFF", "INCLINAISON : DÉSACTIVÉE", "INCLINAZIONE: OFF", "INCLINACIÓN: DESACTIVADA",
                "体の傾き: オフ", "倾身：关", "몸 기울기: 꺼짐", "НАКЛОН: ВЫКЛ" },
            // {0} = head tilt (degrees) for full steering; adds to the lean
            ["options.lean.roll"] = new[] {
                "KOPF KIPPEN: VOLL BEI {0}°", "HEAD TILT: FULL AT {0}°", "TÊTE PENCHÉE : MAX À {0}°", "TESTA INCLINATA: MAX A {0}°", "CABEZA INCLINADA: MÁX. A {0}°",
                "頭の傾き: {0}°で最大", "歪头：{0}° 满舵", "머리 기울기: {0}°에서 최대", "НАКЛОН ГОЛОВЫ: МАКС. ПРИ {0}°" },
            ["options.lean.roll.off"] = new[] {
                "KOPF KIPPEN: AUS", "HEAD TILT: OFF", "TÊTE PENCHÉE : DÉSACTIVÉE", "TESTA INCLINATA: OFF", "CABEZA INCLINADA: DESACTIVADA",
                "頭の傾き: オフ", "歪头：关", "머리 기울기: 꺼짐", "НАКЛОН ГОЛОВЫ: ВЫКЛ" },
            ["options.lean.reset"] = new[] {
                "STANDARDWERTE", "DEFAULTS", "VALEURS PAR DÉFAUT", "VALORI PREDEFINITI", "VALORES PREDETERMINADOS",
                "初期設定に戻す", "恢复默认", "기본값", "ПО УМОЛЧАНИЮ" },
            // {0} = sideways head offset (cm, + = right), {1} = head tilt (degrees, + = right), {2} = resulting steering in percent
            ["options.lean.live"] = new[] {
                "{0} cm · {1}°  →  Lenkung {2} %", "{0} cm · {1}°  →  steering {2} %", "{0} cm · {1}°  →  direction {2} %", "{0} cm · {1}°  →  sterzo {2} %", "{0} cm · {1}°  →  dirección {2} %",
                "{0} cm · {1}°  →  操作 {2} %", "{0} cm · {1}°  →  转向 {2} %", "{0} cm · {1}°  →  조향 {2} %", "{0} см · {1}°  →  руление {2} %" },
            ["options.lean.notracking"] = new[] {
                "Kein Headset erkannt", "No headset tracked", "Aucun casque détecté", "Nessun visore rilevato", "No se detecta ningún visor",
                "ヘッドセットが検出されません", "未检测到头显", "헤드셋이 감지되지 않음", "Шлем не обнаружен" },
            ["options.tab.sound"] = new[] {
                "TON", "SOUND", "SON", "AUDIO", "SONIDO",
                "サウンド", "声音", "사운드", "ЗВУК" },
            ["options.tab.sensor"] = new[] {
                "SENSOR", "SENSOR", "CAPTEUR", "SENSORE", "SENSOR",
                "センサー", "传感器", "센서", "ДАТЧИК" },
            ["options.cadence.search"] = new[] {
                "NEU SUCHEN", "SEARCH AGAIN", "RECHERCHER", "CERCA DI NUOVO", "BUSCAR DE NUEVO",
                "再検索", "重新搜索", "다시 검색", "ИСКАТЬ СНОВА" },

            // ---------- Track selection (opens from "Start race") ----------
            ["track.title"] = new[] {
                "STRECKE WÄHLEN", "CHOOSE TRACK", "CHOISIR LE CIRCUIT", "SCEGLI IL CIRCUITO", "ELIGE CIRCUITO",
                "コース選択", "选择赛道", "트랙 선택", "ВЫБОР ТРАССЫ" },
            ["track.go"] = new[] {
                "LOS!", "GO!", "C'EST PARTI !", "VIA!", "¡VAMOS!",
                "スタート！", "出发！", "출발!", "ПОЕХАЛИ!" },
            // Online: title page button, lobby (menu), grid panel and result buttons
            ["track.online"] = new[] {
                "ONLINE", "ONLINE", "EN LIGNE",
                "ONLINE", "EN LÍNEA",
                "オンライン", "联机", "온라인", "ОНЛАЙН" },
            ["online.connecting"] = new[] {
                "VERBINDE...", "CONNECTING...", "CONNEXION...",
                "CONNESSIONE...", "CONECTANDO...",
                "接続中...", "连接中...", "연결 중...", "ПОДКЛЮЧЕНИЕ..." },
            ["online.failed"] = new[] {
                "KEINE VERBINDUNG", "NO CONNECTION", "PAS DE CONNEXION",
                "NESSUNA CONNESSIONE", "SIN CONEXIÓN",
                "接続できません", "无法连接", "연결 실패", "НЕТ СВЯЗИ" },
            ["online.lost"] = new[] {
                "VERBINDUNG VERLOREN - RENNEN ABGEBROCHEN", "CONNECTION LOST - RACE CANCELLED", "CONNEXION PERDUE - COURSE ANNULÉE",
                "CONNESSIONE PERSA - GARA ANNULLATA", "CONEXIÓN PERDIDA - CARRERA CANCELADA",
                "接続が切れました - レース中止", "连接中断 - 比赛取消", "연결 끊김 - 레이스 취소", "СВЯЗЬ ПОТЕРЯНА - ГОНКА ОТМЕНЕНА" },
            ["online.waiting"] = new[] {
                "WARTE AUF WEITERE FAHRER", "WAITING FOR MORE RACERS", "EN ATTENTE D'AUTRES PILOTES",
                "IN ATTESA DI ALTRI PILOTI", "ESPERANDO MÁS PILOTOS",
                "他のレーサーを待っています", "等待更多车手", "다른 레이서를 기다리는 중", "ЖДЁМ ДРУГИХ ГОНЩИКОВ" },
            ["online.pressready"] = new[] {
                "DRÜCKE BEREIT, WENN DU LOSFAHREN WILLST", "PRESS READY WHEN YOU WANT TO GO", "APPUIE SUR PRÊT QUAND TU VEUX PARTIR",
                "PREMI PRONTO QUANDO VUOI PARTIRE", "PULSA LISTO CUANDO QUIERAS SALIR",
                "走りたくなったら準備OKを押してね", "想出发就按准备好了", "출발하려면 준비 완료를 누르세요", "НАЖМИ ГОТОВ, КОГДА ЗАХОЧЕШЬ ЕХАТЬ" },
            ["online.waitready"] = new[] {
                "WARTE, BIS ALLE BEREIT SIND", "WAITING UNTIL EVERYONE IS READY", "ON ATTEND QUE TOUT LE MONDE SOIT PRÊT",
                "ASPETTIAMO CHE TUTTI SIANO PRONTI", "ESPERANDO A QUE TODOS ESTÉN LISTOS",
                "全員の準備を待っています", "等待所有人准备好", "모두 준비될 때까지 기다리는 중", "ЖДЁМ, ПОКА ВСЕ БУДУТ ГОТОВЫ" },
            ["online.waitback"] = new[] {
                "WARTE, BIS ALLE VOM RENNEN ZURÜCK SIND", "WAITING FOR EVERYONE TO COME BACK FROM THE RACE", "ON ATTEND LE RETOUR DE TOUS LES PILOTES",
                "ASPETTIAMO CHE TUTTI TORNINO DALLA GARA", "ESPERANDO A QUE TODOS VUELVAN DE LA CARRERA",
                "全員がレースから戻るのを待っています", "等待所有人比赛归来", "모두 레이스에서 돌아올 때까지 기다리는 중", "ЖДЁМ, ПОКА ВСЕ ВЕРНУТСЯ С ГОНКИ" },
            ["online.starting"] = new[] {
                "LOS GEHT'S!", "HERE WE GO!", "C'EST PARTI !",
                "SI PARTE!", "¡ALLÁ VAMOS!",
                "いくぞ！", "出发啦！", "갑니다!", "ПОЕХАЛИ!" },
            ["online.loading"] = new[] {
                "WARTE AUF ALLE FAHRER", "WAITING FOR ALL RACERS", "EN ATTENTE DE TOUS LES PILOTES",
                "IN ATTESA DI TUTTI I PILOTI", "ESPERANDO A TODOS LOS PILOTOS",
                "全員を待っています", "等待所有车手", "모든 레이서를 기다리는 중", "ЖДЁМ ВСЕХ ГОНЩИКОВ" },
            ["online.you"] = new[] {
                "(DU)", "(YOU)", "(TOI)",
                "(TU)", "(TÚ)",
                "（あなた）", "（你）", "(나)", "(ТЫ)" },
            ["online.ready"] = new[] {
                "BEREIT", "READY", "PRÊT",
                "PRONTO", "LISTO",
                "準備OK", "准备好了", "준비 완료", "ГОТОВ" },
            ["online.unready"] = new[] {
                "DOCH NICHT", "NOT YET", "PAS ENCORE",
                "NON ANCORA", "TODAVÍA NO",
                "やっぱり待って", "先等等", "아직 아니에요", "ЕЩЁ НЕТ" },
            ["online.leave"] = new[] {
                "VERLASSEN", "LEAVE", "QUITTER",
                "ESCI", "SALIR",
                "退出", "离开", "나가기", "ВЫЙТИ" },
            ["online.lobby"] = new[] {
                "LOBBY", "LOBBY", "SALON",
                "LOBBY", "SALA",
                "ロビー", "大厅", "로비", "ЛОББИ" },
            ["online.state.ready"] = new[] {
                "BEREIT", "READY", "PRÊT",
                "PRONTO", "LISTO",
                "準備OK", "已准备", "준비 완료", "ГОТОВ" },
            ["online.state.choosing"] = new[] {
                "WÄHLT...", "CHOOSING...", "CHOISIT...",
                "SCEGLIE...", "ELIGIENDO...",
                "選択中...", "选择中...", "선택 중...", "ВЫБИРАЕТ..." },
            ["online.state.racing"] = new[] {
                "IM RENNEN", "RACING", "EN COURSE",
                "IN GARA", "EN CARRERA",
                "レース中", "比赛中", "레이스 중", "В ГОНКЕ" },
            ["online.state.results"] = new[] {
                "BEI DEN RESULTATEN", "AT THE RESULTS", "AUX RÉSULTATS",
                "AI RISULTATI", "EN LOS RESULTADOS",
                "結果を見ています", "查看成绩中", "결과 보는 중", "СМОТРИТ ИТОГИ" },
            ["online.state.loading"] = new[] {
                "LÄDT...", "LOADING...", "CHARGEMENT...",
                "CARICAMENTO...", "CARGANDO...",
                "読み込み中...", "加载中...", "로딩 중...", "ЗАГРУЗКА..." },
            ["online.state.grid"] = new[] {
                "AM START", "ON THE GRID", "SUR LA GRILLE",
                "IN GRIGLIA", "EN PARRILLA",
                "スタート位置", "已就位", "출발선", "НА СТАРТЕ" },
            // {0} = the player's name (Options > General)
            ["options.name"] = new[] {
                "NAME: {0}", "NAME: {0}", "NOM : {0}",
                "NOME: {0}", "NOMBRE: {0}",
                "名前: {0}", "名字：{0}", "이름: {0}", "ИМЯ: {0}" },
            // Name entry page (first start, Options > General)
            ["name.title"] = new[] {
                "WIE HEISST DU?", "WHAT'S YOUR NAME?", "COMMENT T'APPELLES-TU ?",
                "COME TI CHIAMI?", "¿CÓMO TE LLAMAS?",
                "名前は？", "你叫什么名字？", "이름이 뭐예요?", "КАК ТЕБЯ ЗОВУТ?" },
            ["name.hint"] = new[] {
                "SO SEHEN DICH DIE ANDEREN IN ONLINE-RENNEN", "THIS IS HOW OTHERS SEE YOU IN ONLINE RACES", "C'EST AINSI QUE LES AUTRES TE VOIENT EN LIGNE",
                "COSÌ TI VEDONO GLI ALTRI NELLE GARE ONLINE", "ASÍ TE VERÁN LOS DEMÁS EN LAS CARRERAS EN LÍNEA",
                "オンラインレースで表示される名前です", "联机比赛中其他人看到的名字", "온라인 레이스에서 표시되는 이름이에요", "ТАК ТЕБЯ УВИДЯТ ДРУГИЕ В ОНЛАЙН-ГОНКАХ" },
            ["name.delete"] = new[] {
                "LÖSCHEN", "DELETE", "EFFACER",
                "CANCELLA", "BORRAR",
                "削除", "删除", "지우기", "СТЕРЕТЬ" },
            ["name.space"] = new[] {
                "LEERZEICHEN", "SPACE", "ESPACE",
                "SPAZIO", "ESPACIO",
                "スペース", "空格", "띄어쓰기", "ПРОБЕЛ" },
            ["name.cancel"] = new[] {
                "ABBRECHEN", "CANCEL", "ANNULER",
                "ANNULLA", "CANCELAR",
                "キャンセル", "取消", "취소", "ОТМЕНА" },
            ["name.ok"] = new[] {
                "OK", "OK", "OK",
                "OK", "OK",
                "OK", "确定", "확인", "ОК" },
            // {0} = name of the chosen bike
            ["track.bike"] = new[] {
                "BIKE: {0}", "BIKE: {0}", "MOTO : {0}", "MOTO: {0}", "MOTO: {0}",
                "バイク: {0}", "摩托：{0}", "바이크: {0}", "БАЙК: {0}" },
            // {0} = number of the shown track, {1} = number of tracks
            ["track.counter"] = new[] {
                "STRECKE {0}/{1}", "TRACK {0}/{1}", "CIRCUIT {0}/{1}", "CIRCUITO {0}/{1}", "CIRCUITO {0}/{1}",
                "コース {0}/{1}", "赛道 {0}/{1}", "트랙 {0}/{1}", "ТРАССА {0}/{1}" },
            ["track.nopreview"] = new[] {
                "KEIN VORSCHAUBILD", "NO PREVIEW", "PAS D'APERÇU", "NESSUNA ANTEPRIMA", "SIN VISTA PREVIA",
                "プレビューなし", "无预览", "미리보기 없음", "НЕТ ПРЕВЬЮ" },
            ["track.empty"] = new[] {
                "Keine Strecken im Katalog", "No tracks in the catalog", "Aucun circuit dans le catalogue",
                "Nessun circuito nel catalogo", "No hay circuitos en el catálogo",
                "カタログにコースがありません", "目录中没有赛道", "카탈로그에 트랙이 없습니다", "В каталоге нет трасс" },

            // ---------- Built-in content (used by the default Track/Bike Definitions via their name keys) ----------
            ["track.starter.name"] = new[] {
                "STARTSTRECKE", "STARTER TRACK", "CIRCUIT DE DÉPART", "CIRCUITO INIZIALE", "CIRCUITO INICIAL",
                "スターターコース", "入门赛道", "스타터 트랙", "СТАРТОВАЯ ТРАССА" },
            ["track.starter.desc"] = new[] {
                "Neon-Rundkurs mit Steilkurven, Halfpipe und Röhre",
                "Neon circuit with banked turns, a half-pipe and a tube",
                "Circuit néon avec virages relevés, half-pipe et tube",
                "Circuito al neon con curve sopraelevate, half-pipe e tubo",
                "Circuito de neón con curvas peraltadas, half-pipe y tubo",
                "バンク、ハーフパイプ、チューブのあるネオンサーキット",
                "带倾斜弯道、半管和管道的霓虹赛道",
                "뱅크 코너, 하프파이프, 튜브가 있는 네온 서킷",
                "Неоновая трасса с виражами, хафпайпом и трубой" },
            // ---------- Track presets (HoverRacer/New Tracks) ----------
            ["track.difficulty.easy"] = new[] {
                "LEICHT", "EASY", "FACILE", "FACILE", "FÁCIL",
                "かんたん", "简单", "쉬움", "ЛЁГКАЯ" },
            ["track.difficulty.medium"] = new[] {
                "MITTEL", "MEDIUM", "MOYEN", "MEDIO", "MEDIO",
                "ふつう", "中等", "보통", "СРЕДНЯЯ" },
            ["track.difficulty.hard"] = new[] {
                "SCHWER", "HARD", "DIFFICILE", "DIFFICILE", "DIFÍCIL",
                "むずかしい", "困难", "어려움", "СЛОЖНАЯ" },
            // ---------- Leagues (AI difficulty, LeagueDefinition) ----------
            ["league.spark"] = new[] {
                "Funken-Liga", "Spark League", "Ligue Étincelle", "Lega Scintilla", "Liga Chispa",
                "スパークリーグ", "火花联赛", "스파크 리그", "Лига «Искра»" },
            ["league.bolt"] = new[] {
                "Blitz-Liga", "Bolt League", "Ligue Éclair", "Lega Fulmine", "Liga Rayo",
                "ライトニングリーグ", "闪电联赛", "라이트닝 리그", "Лига «Молния»" },
            ["league.nova"] = new[] {
                "Nova-Liga", "Nova League", "Ligue Nova", "Lega Nova", "Liga Nova",
                "ノヴァリーグ", "新星联赛", "노바 리그", "Лига «Сверхновая»" },
            ["league.locked"] = new[] {
                "GESPERRT – schliesse zuerst die {0} ab", "LOCKED – complete the {0} first", "VERROUILLÉ – terminez d'abord la {0}", "BLOCCATO – completa prima la {0}", "BLOQUEADO – completa primero la {0}",
                "ロック中 – 先に{0}をクリアしよう", "未解锁 – 请先完成{0}", "잠김 – {0} 완료 시 해제", "ЗАКРЫТО – сначала пройдите: {0}" },
            ["track.best"] = new[] {
                "BESTER PLATZ {0}.  ·  BESTZEIT {1}  ·  BESTE RUNDE {2}",
                "BEST PLACE {0}  ·  BEST TIME {1}  ·  BEST LAP {2}",
                "MEILLEURE PLACE {0}  ·  MEILLEUR TEMPS {1}  ·  MEILLEUR TOUR {2}",
                "MIGLIOR POSIZIONE {0}  ·  MIGLIOR TEMPO {1}  ·  GIRO MIGLIORE {2}",
                "MEJOR PUESTO {0}  ·  MEJOR TIEMPO {1}  ·  MEJOR VUELTA {2}",
                "最高順位 {0}位  ·  ベストタイム {1}  ·  ベストラップ {2}",
                "最佳名次 第{0}名  ·  最佳成绩 {1}  ·  最快圈 {2}",
                "최고 순위 {0}위  ·  최고 기록 {1}  ·  최고 랩 {2}",
                "ЛУЧШЕЕ МЕСТО {0}  ·  ЛУЧШЕЕ ВРЕМЯ {1}  ·  ЛУЧШИЙ КРУГ {2}" },
            ["track.locked"] = new[] {
                "GESPERRT – Platz {0} oder besser auf {1} schaltet sie frei", "LOCKED – place {0} or better on {1} unlocks it", "VERROUILLÉ – terminez dans les {0} premiers sur {1}", "BLOCCATO – arriva tra i primi {0} su {1}", "BLOQUEADO – termina entre los {0} primeros en {1}",
                "ロック中 – {1}で{0}位以内に入ると解放", "未解锁 – 在{1}中获得前{0}名即可解锁", "잠김 – {1}에서 {0}위 이내로 들어오면 해제", "ЗАКРЫТО – займите место не ниже {0}-го на трассе {1}" },
            ["track.locked.win"] = new[] {
                "GESPERRT – gewinne auf {0}, um sie freizuschalten", "LOCKED – win on {0} to unlock it", "VERROUILLÉ – gagnez sur {0} pour le débloquer", "BLOCCATO – vinci su {0} per sbloccarla", "BLOQUEADO – gana en {0} para desbloquearlo",
                "ロック中 – {0}で優勝すると解放", "未解锁 – 在{0}中获胜即可解锁", "잠김 – {0}에서 우승하면 해제", "ЗАКРЫТО – победите на трассе {0}, чтобы открыть" },
            ["track.sunset.name"] = new[] {
                "SONNENUNTERGANGS-LAGUNE", "SUNSET LAGOON", "LAGON DU COUCHANT", "LAGUNA DEL TRAMONTO", "LAGUNA DEL OCASO",
                "サンセット・ラグーン", "日落泻湖", "선셋 라군", "ЗАКАТНАЯ ЛАГУНА" },
            ["track.sunset.desc"] = new[] {
                "Breite, flache Küstenrunde mit sanften Kurven – ideal zum Einfahren",
                "Wide, flat coastal loop with gentle curves – ideal to warm up",
                "Boucle côtière large et plate aux virages doux – idéale pour s'échauffer",
                "Anello costiero largo e piatto con curve dolci – ideale per scaldarsi",
                "Circuito costero ancho y llano con curvas suaves: ideal para calentar",
                "広くて平らな海辺のコース。ゆるやかなカーブでウォームアップに最適",
                "宽阔平坦的海岸环线，弯道平缓——适合热身",
                "넓고 평평한 해안 코스, 완만한 커브 – 워밍업에 딱",
                "Широкий ровный прибрежный круг с плавными поворотами – для разминки" },
            ["track.aurora.name"] = new[] {
                "POLARLICHT-SCHLUCHT", "AURORA CANYON", "CANYON AURORE", "CANYON DELL'AURORA", "CAÑÓN AURORA",
                "オーロラ・キャニオン", "极光峡谷", "오로라 캐니언", "КАНЬОН АВРОРЫ" },
            ["track.aurora.desc"] = new[] {
                "Achterschleife mit Brücke, Steilkurven und Halfpipe",
                "Figure eight with a bridge, banked turns and a half-pipe",
                "Huit avec pont, virages relevés et half-pipe",
                "Otto con ponte, curve sopraelevate e half-pipe",
                "Ocho con puente, curvas peraltadas y half-pipe",
                "橋、バンク、ハーフパイプのある8の字コース",
                "带桥梁、倾斜弯道和半管的8字赛道",
                "다리, 뱅크 코너, 하프파이프가 있는 8자 코스",
                "Восьмёрка с мостом, виражами и хафпайпом" },
            ["track.magma.name"] = new[] {
                "MAGMAKERN", "MAGMA CORE", "CŒUR DE MAGMA", "NUCLEO DI MAGMA", "NÚCLEO DE MAGMA",
                "マグマ・コア", "熔岩核心", "마그마 코어", "МАГМАТИЧЕСКОЕ ЯДРО" },
            ["track.magma.desc"] = new[] {
                "Schmal und steil: Looping, Röhre und Haarnadelkurven",
                "Narrow and steep: a loop, a tube and hairpins",
                "Étroit et raide : looping, tube et épingles",
                "Stretto e ripido: giro della morte, tubo e tornanti",
                "Estrecho y empinado: rizo, tubo y horquillas",
                "狭くて急勾配：ループ、チューブ、ヘアピン",
                "狭窄陡峭：环形翻转、管道和发夹弯",
                "좁고 가파름: 루프, 튜브, 헤어핀",
                "Узко и круто: мёртвая петля, труба и шпильки" },
            ["track.desert.name"] = new[] {
                "WÜSTENSPIEGELUNG", "DESERT MIRAGE", "MIRAGE DU DÉSERT", "MIRAGGIO NEL DESERTO", "ESPEJISMO DEL DESIERTO",
                "砂漠の蜃気楼", "沙漠蜃景", "사막의 신기루", "МИРАЖ ПУСТЫНИ" },
            ["track.desert.desc"] = new[] {
                "Weite Wüstenrunde mit einer sanften Überführung",
                "Wide desert loop with one gentle flyover",
                "Grande boucle dans le désert avec un passage supérieur en douceur",
                "Ampio anello nel deserto con un dolce cavalcavia",
                "Amplio circuito por el desierto con un suave paso elevado",
                "ゆるやかな立体交差がひとつある広い砂漠のコース",
                "宽阔的沙漠环线，带一座平缓的立交",
                "완만한 고가 교차로가 하나 있는 넓은 사막 코스",
                "Широкий пустынный круг с одной пологой эстакадой" },
            ["track.skyline.name"] = new[] {
                "NEON-SKYLINE", "NEON SKYLINE", "HORIZON NÉON", "SKYLINE AL NEON", "SKYLINE DE NEÓN",
                "ネオン・スカイライン", "霓虹天际线", "네온 스카이라인", "НЕОНОВЫЙ СИЛУЭТ" },
            ["track.skyline.desc"] = new[] {
                "Stadtautobahn mit zwei Spiralrampen und zwei Überkreuzungen",
                "City highway with two spiral ramps and two crossings",
                "Autoroute urbaine avec deux rampes en spirale et deux croisements",
                "Superstrada urbana con due rampe a spirale e due incroci",
                "Autopista urbana con dos rampas en espiral y dos cruces",
                "2つのらせんランプと2つの立体交差がある都市高速",
                "带两条螺旋匝道和两处交叉的城市高速",
                "나선형 램프 두 개와 교차로 두 개가 있는 도시 고속도로",
                "Городская трасса с двумя спиральными съездами и двумя пересечениями" },
            ["track.glacier.name"] = new[] {
                "GLETSCHERKNOTEN", "GLACIER KNOT", "NŒUD GLACIAIRE", "NODO DEL GHIACCIAIO", "NUDO GLACIAR",
                "氷河ノット", "冰川之结", "빙하 매듭", "ЛЕДНИКОВЫЙ УЗЕЛ" },
            ["track.glacier.desc"] = new[] {
                "Kleeblattknoten: drei Kreuzungen, steile Hügel, Röhre und Halfpipe",
                "Trefoil knot: three crossings, steep hills, a tube and a half-pipe",
                "Nœud de trèfle : trois croisements, collines raides, tube et half-pipe",
                "Nodo a trifoglio: tre incroci, colline ripide, tubo e half-pipe",
                "Nudo de trébol: tres cruces, colinas empinadas, tubo y half-pipe",
                "三つ葉結び：3つの立体交差、急な丘、チューブとハーフパイプ",
                "三叶结：三处交叉、陡坡、管道和半管",
                "세잎 매듭: 교차로 세 개, 가파른 언덕, 튜브와 하프파이프",
                "Узел-трилистник: три пересечения, крутые холмы, труба и хафпайп" },
            ["track.dune.name"] = new[] {
                "DÜNENHÜPFER", "DUNE HOPPER", "SAUTE-DUNES", "SALTADUNE", "SALTADUNAS",
                "デューンホッパー", "沙丘跳跃", "듄 호퍼", "ПРЫГУН ПО ДЮНАМ" },
            ["track.dune.desc"] = new[] {
                "Drei kurze Sprünge über Lücken zwischen sonnigen Dünen",
                "Three short jumps over gaps between sunny dunes",
                "Trois petits sauts au-dessus de brèches entre des dunes ensoleillées",
                "Tre brevi salti sopra varchi tra dune soleggiate",
                "Tres saltos cortos sobre huecos entre dunas soleadas",
                "日差しの砂丘の間で3回の短いギャップジャンプ",
                "在阳光沙丘间飞越三处短缺口",
                "햇살 가득한 모래언덕 사이 세 번의 짧은 갭 점프",
                "Три коротких прыжка через разрывы среди солнечных дюн" },
            ["track.rooftop.name"] = new[] {
                "ÜBER DEN DÄCHERN", "ROOFTOP RUN", "COURSE SUR LES TOITS", "CORSA SUI TETTI", "CARRERA EN LAS AZOTEAS",
                "ルーフトップ・ラン", "屋顶疾驰", "루프탑 런", "ПО КРЫШАМ" },
            ["track.rooftop.desc"] = new[] {
                "Nachts über die Dächer der Stadt, drei Sprünge zwischen Hochhäusern",
                "Across the city roofs at night, three jumps between buildings",
                "Sur les toits de la ville la nuit, trois sauts entre les immeubles",
                "Sui tetti della città di notte, tre salti tra i palazzi",
                "Por las azoteas de la ciudad de noche, tres saltos entre edificios",
                "夜の街の屋上を駆け、ビルの間を3回ジャンプ",
                "夜间飞驰城市屋顶，在楼宇间三次飞跃",
                "밤의 도시 옥상 위, 빌딩 사이 세 번의 점프",
                "Ночью по крышам города, три прыжка между домами" },
            ["track.canyon.name"] = new[] {
                "SCHLUCHTSPRUNG", "CANYON LEAP", "SAUT DU CANYON", "SALTO DEL CANYON", "SALTO DEL CAÑÓN",
                "キャニオン・リープ", "峡谷飞跃", "캐니언 리프", "ПРЫЖОК ЧЕРЕЗ КАНЬОН" },
            ["track.canyon.desc"] = new[] {
                "Enge Kurven und ein 50-m-Sprung über den Canyon – nur mit Tempo",
                "Tight bends and a 50 m leap across the canyon – only at full speed",
                "Virages serrés et un saut de 50 m au-dessus du canyon – à pleine vitesse",
                "Curve strette e un salto di 50 m sul canyon – solo a tutta velocità",
                "Curvas cerradas y un salto de 50 m sobre el cañón: solo a toda velocidad",
                "タイトなコーナーと50mのキャニオンジャンプ――全開で挑め",
                "急弯与跨越峡谷的50米飞跃——全速才能成功",
                "급커브와 협곡을 넘는 50m 점프 – 전속력으로만",
                "Крутые повороты и прыжок на 50 м через каньон – только на полной скорости" },
            ["bike.default.name"] = new[] {
                "PROTOTYP", "PROTOTYPE", "PROTOTYPE", "PROTOTIPO", "PROTOTIPO",
                "プロトタイプ", "原型机", "프로토타입", "ПРОТОТИП" },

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
                "Auf diesem Gerät nicht verfügbar",
                "Not available on this device",
                "Non disponible sur cet appareil",
                "Non disponibile su questo dispositivo",
                "No disponible en este dispositivo",
                "このデバイスでは使用できません",
                "此设备不支持",
                "이 기기에서는 사용할 수 없습니다",
                "Недоступно на этом устройстве" },
            ["cadence.permission"] = new[] {
                "Bluetooth-Berechtigung fehlt  ·  in den Einstellungen bei der App erlauben",
                "Bluetooth permission missing  ·  allow it for the app in the settings",
                "Autorisation Bluetooth manquante  ·  autorisez-la pour l'app dans les réglages",
                "Permesso Bluetooth mancante  ·  consentilo per l'app nelle impostazioni",
                "Falta el permiso de Bluetooth  ·  permítelo para la app en los ajustes",
                "Bluetooth の権限がありません  ·  設定でアプリに許可してください",
                "缺少蓝牙权限  ·  请在设置中为本应用允许",
                "블루투스 권한이 없습니다  ·  설정에서 앱에 허용하세요",
                "Нет разрешения Bluetooth  ·  разрешите его приложению в настройках" },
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
            // {0} = current lap, {1} = laps in the race
            ["hud.lap"] = new[] {
                "Runde: {0}/{1}", "Lap: {0}/{1}", "Tour : {0}/{1}", "Giro: {0}/{1}", "Vuelta: {0}/{1}",
                "ラップ: {0}/{1}", "圈数：{0}/{1}", "랩: {0}/{1}", "Круг: {0}/{1}" },
            ["hud.position"] = new[] {
                "Platz: {0}/{1}", "Pos: {0}/{1}", "Pos. : {0}/{1}", "Pos.: {0}/{1}", "Pos.: {0}/{1}",
                "順位: {0}/{1}", "名次：{0}/{1}", "순위: {0}/{1}", "Место: {0}/{1}" },
            // {0} = energy in percent
            ["hud.energy"] = new[] {
                "ENERGIE {0} %", "ENERGY {0} %", "ÉNERGIE {0} %", "ENERGIA {0} %", "ENERGÍA {0} %",
                "エネルギー {0}%", "能量 {0}%", "에너지 {0}%", "ЭНЕРГИЯ {0} %" },
            // Shown (blinking) while the energy is at 0 and the bike has no thrust
            ["hud.failure"] = new[] {
                "SYSTEMAUSFALL", "SYSTEM FAILURE", "PANNE SYSTÈME", "GUASTO DI SISTEMA", "FALLO DEL SISTEMA",
                "システムダウン", "系统故障", "시스템 고장", "СБОЙ СИСТЕМЫ" },
            // Start countdown: each language's usual start call, not a word-for-word translation
            ["countdown.ready"] = new[] {
                "ACHTUNG!", "READY!", "À VOS MARQUES !", "PRONTI!", "¡PREPARADOS!",
                "いくぞ！", "各就各位！", "제자리에!", "НА СТАРТ!" },
            ["countdown.set"] = new[] {
                "FERTIG!", "SET!", "PRÊTS !", "PARTENZA!", "¡LISTOS!",
                "よーい！", "预备！", "준비!", "ВНИМАНИЕ!" },
            ["countdown.go"] = new[] {
                "LOS!", "GO!", "PARTEZ !", "VIA!", "¡YA!",
                "ドン！", "出发！", "출발!", "МАРШ!" },
            ["hud.best"] = new[] {
                "Beste", "Best", "Meilleur", "Migliore", "Mejor",
                "ベスト", "最佳", "최고", "Лучший" },
            ["hud.hint.vr"] = new[] {
                "Y: zentrieren   X: zurücksetzen   Menütaste: Hauptmenü",
                "Y: recenter   X: reset   Menu button: main menu",
                "Y : recentrer   X : réinitialiser   Bouton menu : menu principal",
                "Y: ricentra   X: reset   Tasto menu: menu principale",
                "Y: recentrar   X: reiniciar   Botón menú: menú principal",
                "Y: リセンター   X: リセット   メニューボタン: メインメニュー",
                "Y：重新居中   X：重置   菜单键：主菜单",
                "Y: 재정렬   X: 리셋   메뉴 버튼: 메인 메뉴",
                "Y: центрировать   X: сброс   Кнопка меню: главное меню" },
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

            // ---------- Extras (pickup pads) ----------
            ["item.turbo"] = new[] {
                "TURBO", "TURBO", "TURBO", "TURBO", "TURBO",
                "ターボ", "涡轮", "터보", "ТУРБО" },
            ["item.shield"] = new[] {
                "SCHILD", "SHIELD", "BOUCLIER", "SCUDO", "ESCUDO",
                "シールド", "护盾", "실드", "ЩИТ" },
            ["item.autopilot"] = new[] {
                "AUTOPILOT", "AUTOPILOT", "PILOTE AUTO", "AUTOPILOTA", "PILOTO AUTOMÁTICO",
                "オートパイロット", "自动驾驶", "오토파일럿", "АВТОПИЛОТ" },
            ["item.missile"] = new[] {
                "SUCHRAKETE", "SEEKER MISSILE", "MISSILE CHERCHEUR", "MISSILE A RICERCA", "MISIL BUSCADOR",
                "追尾ミサイル", "追踪导弹", "유도 미사일", "САМОНАВОДЯЩАЯСЯ РАКЕТА" },
            ["item.shockwave"] = new[] {
                "SCHOCKWELLE", "SHOCKWAVE", "ONDE DE CHOC", "ONDA D'URTO", "ONDA EXPANSIVA",
                "衝撃波", "冲击波", "충격파", "УДАРНАЯ ВОЛНА" },
            // {0} = name of the held extra (coloured), {1} = energy it gives when converted
            ["hud.item.vr"] = new[] {
                "{0}   A: einsetzen   B: +{1} Energie", "{0}   A: use   B: +{1} energy", "{0}   A : utiliser   B : +{1} énergie",
                "{0}   A: usa   B: +{1} energia", "{0}   A: usar   B: +{1} energía",
                "{0}   A: 使う   B: エネルギー +{1}", "{0}   A：使用   B：能量 +{1}", "{0}   A: 사용   B: 에너지 +{1}",
                "{0}   A: применить   B: +{1} энергии" },
            // Keys are physical positions: Q on a US keyboard is A on a French AZERTY keyboard
            ["hud.item.desktop"] = new[] {
                "{0}   E: einsetzen   Q: +{1} Energie", "{0}   E: use   Q: +{1} energy", "{0}   E : utiliser   A : +{1} énergie",
                "{0}   E: usa   Q: +{1} energia", "{0}   E: usar   Q: +{1} energía",
                "{0}   E: 使う   Q: エネルギー +{1}", "{0}   E：使用   Q：能量 +{1}", "{0}   E: 사용   Q: 에너지 +{1}",
                "{0}   E: применить   Q: +{1} энергии" },
            // {0} = name of the running extra, {1} = seconds left
            ["hud.item.active"] = new[] {
                "{0} {1} s", "{0} {1} s", "{0} {1} s", "{0} {1} s", "{0} {1} s",
                "{0} {1}秒", "{0} {1} 秒", "{0} {1}초", "{0} {1} с" },

            // Blinks in the cockpit while a seeker missile flies at the player
            ["hud.missile.warning"] = new[] {
                "RAKETE IM ANFLUG!", "MISSILE INCOMING!", "MISSILE EN APPROCHE !", "MISSILE IN ARRIVO!", "¡MISIL ENTRANTE!",
                "ミサイル接近！", "导弹来袭！", "미사일 접근!", "РАКЕТА НА ПОДЛЁТЕ!" },

            // Blinks in the cockpit while the player drives against the race direction
            ["hud.wrongway"] = new[] {
                "FALSCHE RICHTUNG!", "WRONG WAY!", "MAUVAIS SENS !", "CONTROMANO!", "¡SENTIDO CONTRARIO!",
                "逆走！", "方向错误！", "역주행!", "НЕ ТУДА!" },

            // ---------- Result screen after the finish ----------
            ["result.unlock.track"] = new[] {
                "NEUE STRECKE FREI: {0}", "NEW TRACK UNLOCKED: {0}", "NOUVEAU CIRCUIT DÉBLOQUÉ : {0}", "NUOVA PISTA SBLOCCATA: {0}", "NUEVO CIRCUITO DESBLOQUEADO: {0}",
                "新コース解放: {0}", "新赛道已解锁：{0}", "새 트랙 해제: {0}", "НОВАЯ ТРАССА ОТКРЫТА: {0}" },
            ["result.unlock.league"] = new[] {
                "NEUE LIGA FREI: {0}", "NEW LEAGUE UNLOCKED: {0}", "NOUVELLE LIGUE DÉBLOQUÉE : {0}", "NUOVA LEGA SBLOCCATA: {0}", "NUEVA LIGA DESBLOQUEADA: {0}",
                "新リーグ解放: {0}", "新联赛已解锁：{0}", "새 리그 해제: {0}", "НОВАЯ ЛИГА ОТКРЫТА: {0}" },
            ["result.unlock.cleared"] = new[] {
                "LIGA ABGESCHLOSSEN!", "LEAGUE COMPLETE!", "LIGUE TERMINÉE !", "LEGA COMPLETATA!", "¡LIGA COMPLETADA!",
                "リーグ制覇！", "联赛完成！", "리그 정복!", "ЛИГА ПРОЙДЕНА!" },
            ["result.unlock.need"] = new[] {
                "Platz {0} oder besser schaltet die nächste Strecke frei", "Place {0} or better unlocks the next track", "Finissez dans les {0} premiers pour débloquer le circuit suivant", "Arriva tra i primi {0} per sbloccare la pista successiva", "Termina entre los {0} primeros para desbloquear el siguiente circuito",
                "{0}位以内で次のコースが解放", "获得前{0}名即可解锁下一条赛道", "{0}위 이내로 들어오면 다음 트랙 해제", "Займите место не ниже {0}-го, чтобы открыть следующую трассу" },
            ["result.unlock.need.win"] = new[] {
                "Ein Sieg schaltet die nächste Strecke frei", "A win unlocks the next track", "Une victoire débloque le circuit suivant", "Una vittoria sblocca la pista successiva", "Una victoria desbloquea el siguiente circuito",
                "優勝で次のコースが解放", "获胜即可解锁下一条赛道", "우승하면 다음 트랙 해제", "Победа открывает следующую трассу" },
            ["result.bravo"] = new[] {
                "BRAVO!", "BRAVO!", "BRAVO !", "BRAVO!", "¡BRAVO!",
                "ブラボー！", "太棒了！", "브라보!", "БРАВО!" },
            ["result.pfui"] = new[] {
                "PFUI!", "BOO!", "HOUUU !", "BUUU!", "¡BUUU!",
                "ブーッ！", "太逊了！", "우우~!", "ФУ!" },
            ["result.comment.win"] = new[] {
                "Unschlagbar! Die KI hat nur deine Rücklichter gesehen.",
                "Unbeatable! The AI only saw your tail lights.",
                "Imbattable ! L'IA n'a vu que tes feux arrière.",
                "Imbattibile! L'IA ha visto solo i tuoi fanali posteriori.",
                "¡Imbatible! La IA solo vio tus luces traseras.",
                "無敵！AIはあなたのテールライトしか見ていない。",
                "无人能敌！AI 只看到了你的尾灯。",
                "무적! AI는 당신의 후미등만 봤어요.",
                "Непобедим! ИИ видел только твои задние огни." },
            ["result.comment.good"] = new[] {
                "Stark gefahren - fast ganz oben!",
                "Strong ride - almost at the top!",
                "Belle course - presque au sommet !",
                "Bella gara: quasi in cima!",
                "¡Buena carrera, casi en lo más alto!",
                "ナイスラン！あと一歩でトップ！",
                "跑得漂亮——差一点就登顶了！",
                "멋진 주행! 정상까지 거의 다 왔어요!",
                "Отличная гонка - почти на вершине!" },
            ["result.comment.bad"] = new[] {
                "Die KI winkt dir freundlich zu ... von weit vorne.",
                "The AI waves at you kindly ... from far ahead.",
                "L'IA te fait coucou ... de très loin devant.",
                "L'IA ti saluta gentilmente ... da molto più avanti.",
                "La IA te saluda amablemente ... desde muy por delante.",
                "AIが手を振っている…はるか前方から。",
                "AI 友好地向你挥手……在遥远的前方。",
                "AI가 친절하게 손을 흔드네요... 저 멀리 앞에서.",
                "ИИ дружелюбно машет тебе ... издалека впереди." },
            ["result.comment.last"] = new[] {
                "Letzter Platz. Ernsthaft? Die Hoverbikes schämen sich.",
                "Last place. Seriously? Even the hoverbikes are embarrassed.",
                "Dernier. Sérieusement ? Même les hoverbikes ont honte.",
                "Ultimo posto. Sul serio? Si vergognano perfino gli hoverbike.",
                "Último puesto. ¿En serio? Hasta las hoverbikes se avergüenzan.",
                "最下位。本気？ホバーバイクも恥ずかしがってるよ。",
                "倒数第一。认真的吗？连悬浮摩托都替你害臊。",
                "꼴찌. 진심이에요? 호버바이크도 부끄러워해요.",
                "Последнее место. Серьёзно? Даже ховербайкам стыдно." },
            // Online race: the others are people, not the AI
            ["result.online.win"] = new[] {
                "Gewonnen! Die anderen haben heute vor allem deine Rücklichter gesehen.",
                "You won! Today the others mostly saw your tail lights.",
                "Victoire ! Aujourd'hui, les autres ont surtout vu tes feux arrière.",
                "Vittoria! Oggi gli altri hanno visto soprattutto i tuoi fanali posteriori.",
                "¡Victoria! Hoy los demás vieron sobre todo tus luces traseras.",
                "優勝！今日はみんなあなたのテールライトばかり見ていた。",
                "赢了！今天其他人看到的主要是你的尾灯。",
                "우승! 오늘 다른 사람들은 주로 당신의 후미등을 봤어요.",
                "Победа! Сегодня остальные видели в основном твои задние огни." },
            ["result.online.good"] = new[] {
                "Stark gefahren - der Sieg war zum Greifen nah!",
                "Strong ride - victory was within reach!",
                "Belle course - la victoire était à portée de main !",
                "Bella gara: la vittoria era a portata di mano!",
                "¡Buena carrera, la victoria estaba al alcance!",
                "ナイスラン！勝利は目の前だった！",
                "跑得漂亮——胜利近在咫尺！",
                "멋진 주행! 우승이 눈앞에 있었어요!",
                "Отличная гонка - победа была совсем рядом!" },
            ["result.online.bad"] = new[] {
                "Gut mitgehalten - beim nächsten Mal liegt noch mehr drin!",
                "You kept up well - there's more in it next time!",
                "Bien accroché - la prochaine fois, tu peux faire encore mieux !",
                "Hai tenuto bene il passo: la prossima volta puoi fare di più!",
                "¡Aguantaste bien el ritmo, la próxima vez puedes dar más!",
                "よく食らいついた！次はもっといける！",
                "跟得不错——下次还能更好！",
                "잘 따라갔어요! 다음엔 더 잘할 수 있어요!",
                "Хорошо держался - в следующий раз получится ещё лучше!" },
            ["result.online.last"] = new[] {
                "War wohl nicht ganz dein Tag - vielleicht nächstes Mal?",
                "Not quite your day - maybe next time?",
                "Pas vraiment ton jour - peut-être la prochaine fois ?",
                "Non proprio la tua giornata: forse la prossima volta?",
                "No fue tu día - ¿quizás la próxima vez?",
                "今日はついてなかったね。次こそは？",
                "今天不太走运——下次再来？",
                "오늘은 운이 없었네요. 다음엔 어때요?",
                "Не твой день - может, в следующий раз?" },
            ["online.aborted"] = new[] {
                "ALLE ANDEREN SIND WEG - RENNEN ABGEBROCHEN", "EVERYONE ELSE LEFT - RACE CANCELLED",
                "TOUS LES AUTRES SONT PARTIS - COURSE ANNULÉE", "GLI ALTRI SE NE SONO ANDATI - GARA ANNULLATA",
                "TODOS LOS DEMÁS SE FUERON - CARRERA CANCELADA",
                "他の全員が退出 - レース中止", "其他人都离开了 - 比赛取消", "모두 나갔어요 - 레이스 취소",
                "ВСЕ ОСТАЛЬНЫЕ УШЛИ - ГОНКА ОТМЕНЕНА" },
            // {0} = own position, {1} = number of bikes
            ["result.place"] = new[] {
                "PLATZ {0} VON {1}", "PLACE {0} OF {1}", "PLACE {0} SUR {1}", "POSIZIONE {0} SU {1}", "PUESTO {0} DE {1}",
                "{1}台中 {0}位", "第 {0} 名（共 {1} 名）", "{1}명 중 {0}위", "МЕСТО {0} ИЗ {1}" },
            // {0} = race time, {1} = best lap
            ["result.times"] = new[] {
                "Zeit {0}   Beste Runde {1}", "Time {0}   Best lap {1}", "Temps {0}   Meilleur tour {1}",
                "Tempo {0}   Giro migliore {1}", "Tiempo {0}   Mejor vuelta {1}",
                "タイム {0}   ベストラップ {1}", "用时 {0}   最佳圈速 {1}", "기록 {0}   베스트 랩 {1}", "Время {0}   Лучший круг {1}" },
            ["result.hint.vr"] = new[] {
                "A: nochmal fahren   B oder Menütaste: Streckenwahl",
                "A: race again   B or menu button: track selection",
                "A : rejouer   B ou bouton menu : choix du circuit",
                "A: corri di nuovo   B o tasto menu: scelta pista",
                "A: correr otra vez   B o botón menú: elegir circuito",
                "A: もう一度   B またはメニューボタン: コース選択",
                "A：再来一局   B 或菜单键：选择赛道",
                "A: 다시 달리기   B 또는 메뉴 버튼: 트랙 선택",
                "A: ещё раз   B или кнопка меню: выбор трассы" },
            ["result.hint.desktop"] = new[] {
                "Enter: nochmal fahren   Esc: Streckenwahl   (oder klicken)",
                "Enter: race again   Esc: track selection   (or click)",
                "Entrée : rejouer   Échap : choix du circuit   (ou cliquez)",
                "Invio: corri di nuovo   Esc: scelta pista   (o clicca)",
                "Intro: correr otra vez   Esc: elegir circuito   (o haz clic)",
                "Enter: もう一度   Esc: コース選択   (クリックも可)",
                "Enter：再来一局   Esc：选择赛道   （或点击）",
                "Enter: 다시 달리기   Esc: 트랙 선택   (또는 클릭)",
                "Enter: ещё раз   Esc: выбор трассы   (или щелчок)" },
            ["result.tracks"] = new[] {
                "STRECKENWAHL",
                "TRACK SELECTION",
                "CHOIX DU CIRCUIT",
                "SCELTA PISTA",
                "ELEGIR CIRCUITO",
                "コース選択",
                "选择赛道",
                "트랙 선택",
                "ВЫБОР ТРАССЫ" },
            ["result.next"] = new[] {
                "NÄCHSTE STRECKE",
                "NEXT TRACK",
                "CIRCUIT SUIVANT",
                "PISTA SUCCESSIVA",
                "SIGUIENTE",
                "次のコース",
                "下一赛道",
                "다음 트랙",
                "ДАЛЬШЕ" },
            ["flat.brake"] = new[] {
                "BREMSE", "BRAKE", "FREIN", "FRENO", "FRENO",
                "ブレーキ", "刹车", "브레이크", "ТОРМОЗ" },
            ["flat.gas"] = new[] {
                "GAS", "GAS", "GAZ", "GAS", "GAS",
                "アクセル", "油门", "가속", "ГАЗ" },
            ["flat.item"] = new[] {
                "EXTRA", "USE EXTRA", "BONUS", "EXTRA", "EXTRA",
                "アイテム", "道具", "아이템", "БОНУС" },
            ["flat.convert"] = new[] {
                "+ ENERGIE", "+ ENERGY", "+ ÉNERGIE", "+ ENERGIA", "+ ENERGÍA",
                "+ エネルギー", "+ 能量", "+ 에너지", "+ ЭНЕРГИЯ" },
            ["flat.again"] = new[] {
                "NOCHMAL", "RACE AGAIN", "REJOUER", "DI NUOVO", "OTRA VEZ",
                "もう一度", "再来一局", "다시 달리기", "ЕЩЁ РАЗ" },
            ["flat.menu"] = new[] {
                "HAUPTMENÜ", "MAIN MENU", "MENU PRINCIPAL", "MENU PRINCIPALE", "MENÚ PRINCIPAL",
                "メインメニュー", "主菜单", "메인 메뉴", "ГЛАВНОЕ МЕНЮ" },
            ["flat.resume"] = new[] {
                "WEITER", "RESUME", "REPRENDRE", "RIPRENDI", "CONTINUAR",
                "再開", "继续", "계속", "ПРОДОЛЖИТЬ" },
            ["flat.reset"] = new[] {
                "BIKE ZURÜCKSETZEN", "RESET BIKE", "REPLACER LA MOTO", "RIPOSIZIONA MOTO", "REINICIAR MOTO",
                "バイクをリセット", "重置摩托", "바이크 리셋", "СБРОСИТЬ БАЙК" },
            // {0} = steering mode
            ["flat.steering"] = new[] {
                "LENKEN: {0}", "STEERING: {0}", "DIRECTION : {0}", "STERZO: {0}", "DIRECCIÓN: {0}",
                "操作: {0}", "转向：{0}", "조향: {0}", "РУЛЕНИЕ: {0}" },
            ["flat.steering.touch"] = new[] {
                "STICK", "STICK", "STICK", "STICK", "STICK",
                "スティック", "摇杆", "스틱", "СТИК" },
            ["flat.steering.tilt"] = new[] {
                "HANDY NEIGEN", "TILT PHONE", "INCLINER LE TÉLÉPHONE", "INCLINA TELEFONO", "INCLINAR MÓVIL",
                "端末を傾ける", "倾斜手机", "폰 기울이기", "НАКЛОН ТЕЛЕФОНА" },
            ["flat.steering.head"] = new[] {
                "KOPF NEIGEN", "TILT HEAD", "INCLINER LA TÊTE", "INCLINA LA TESTA", "INCLINAR CABEZA",
                "頭を傾ける", "歪头", "머리 기울이기", "НАКЛОН ГОЛОВЫ" },
            // Touch layout: which side the virtual stick is on (gas and brake are on the other side)
            ["flat.layout.left"] = new[] {
                "STICK LINKS · GAS RECHTS", "STICK LEFT · GAS RIGHT", "STICK À GAUCHE · GAZ À DROITE", "STICK A SINISTRA · GAS A DESTRA", "STICK IZQUIERDA · GAS DERECHA",
                "スティック左 · アクセル右", "摇杆在左 · 油门在右", "스틱 왼쪽 · 가속 오른쪽", "СТИК СЛЕВА · ГАЗ СПРАВА" },
            ["flat.layout.right"] = new[] {
                "STICK RECHTS · GAS LINKS", "STICK RIGHT · GAS LEFT", "STICK À DROITE · GAZ À GAUCHE", "STICK A DESTRA · GAS A SINISTRA", "STICK DERECHA · GAS IZQUIERDA",
                "スティック右 · アクセル左", "摇杆在右 · 油门在左", "스틱 오른쪽 · 가속 왼쪽", "СТИК СПРАВА · ГАЗ СЛЕВА" },
            ["flat.calibrate"] = new[] {
                "JETZT GERADEAUS = MITTE", "CALIBRATE: THIS IS STRAIGHT", "CALIBRER : TOUT DROIT", "CALIBRA: DRITTO COSÌ", "CALIBRAR: ESTO ES RECTO",
                "キャリブレーション: 今を直進に", "校准：当前为直行", "보정: 지금이 직진", "КАЛИБРОВКА: ЭТО ПРЯМО" },
            // {0} = degrees of phone or head tilt for full steering lock
            ["flat.fullangle"] = new[] {
                "VOLLER EINSCHLAG BEI {0}°", "FULL LOCK AT {0}°", "BRAQUAGE MAX À {0}°", "STERZATA MAX A {0}°", "GIRO MÁXIMO A {0}°",
                "最大舵角 {0}°", "满舵 {0}°", "최대 조향 {0}°", "ПОЛНЫЙ ПОВОРОТ ПРИ {0}°" },
            ["flat.deadzone"] = new[] {
                "TOTZONE: {0} %", "DEAD ZONE: {0} %", "ZONE MORTE : {0} %", "ZONA MORTA: {0} %", "ZONA MUERTA: {0} %",
                "デッドゾーン: {0} %", "死区：{0} %", "데드존: {0} %", "МЁРТВАЯ ЗОНА: {0} %" },
            ["flat.invert.on"] = new[] {
                "LINKS/RECHTS: VERTAUSCHT", "LEFT/RIGHT: SWAPPED", "GAUCHE/DROITE : INVERSÉS", "SINISTRA/DESTRA: INVERTITI", "IZQUIERDA/DERECHA: INVERTIDO",
                "左右: 反転", "左右：反转", "좌우: 반전", "ЛЕВО/ПРАВО: ИНВЕРСИЯ" },
            ["flat.invert.off"] = new[] {
                "LINKS/RECHTS: NORMAL", "LEFT/RIGHT: NORMAL", "GAUCHE/DROITE : NORMAL", "SINISTRA/DESTRA: NORMALE", "IZQUIERDA/DERECHA: NORMAL",
                "左右: 通常", "左右：正常", "좌우: 보통", "ЛЕВО/ПРАВО: ОБЫЧНО" },
            ["flat.autothrottle.on"] = new[] {
                "AUTOMATISCH GAS: AN", "AUTO THROTTLE: ON", "ACCÉLÉRATION AUTO : ACTIVÉE", "ACCELERAZIONE AUTO: ON", "ACELERACIÓN AUTO: ACTIVADA",
                "自動アクセル: オン", "自动油门：开", "자동 가속: 켜짐", "АВТОГАЗ: ВКЛ" },
            // Shown instead of the auto gas switch while the cadence sensor is on (pedalling is the gas then)
            ["flat.autothrottle.sensor"] = new[] {
                "GAS: TRETEN (SENSOR AN)", "GAS: PEDALLING (SENSOR ON)", "GAZ : PÉDALAGE (CAPTEUR ACTIVÉ)", "GAS: PEDALATA (SENSORE ON)", "GAS: PEDALEO (SENSOR ACTIVADO)",
                "アクセル: ペダル (センサー オン)", "油门：踩踏 (传感器开)", "가속: 페달 (센서 켜짐)", "ГАЗ: ПЕДАЛИ (ДАТЧИК ВКЛ)" },
            ["flat.autothrottle.off"] = new[] {
                "AUTOMATISCH GAS: AUS", "AUTO THROTTLE: OFF", "ACCÉLÉRATION AUTO : DÉSACTIVÉE", "ACCELERAZIONE AUTO: OFF", "ACELERACIÓN AUTO: DESACTIVADA",
                "自動アクセル: オフ", "自动油门：关", "자동 가속: 꺼짐", "АВТОГАЗ: ВЫКЛ" },
            // {0} = camera view
            ["flat.camera"] = new[] {
                "KAMERA: {0}", "CAMERA: {0}", "CAMÉRA : {0}", "TELECAMERA: {0}", "CÁMARA: {0}",
                "カメラ: {0}", "镜头：{0}", "카메라: {0}", "КАМЕРА: {0}" },
            ["flat.camera.chase"] = new[] {
                "HINTER DEM BIKE", "CHASE", "POURSUITE", "INSEGUIMENTO", "PERSECUCIÓN",
                "後方視点", "追尾", "추격", "СЗАДИ" },
            ["flat.camera.cockpit"] = new[] {
                "COCKPIT", "COCKPIT", "COCKPIT", "ABITACOLO", "CABINA",
                "コックピット", "驾驶舱", "콕핏", "КОКПИТ" },
            ["flat.camera.next"] = new[] {
                "ab dem nächsten Rennen", "from the next race", "dès la prochaine course", "dalla prossima gara", "desde la próxima carrera",
                "次のレースから", "下一场比赛起生效", "다음 레이스부터", "со следующей гонки" },
            ["flat.head.starting"] = new[] {
                "Selfie-Kamera startet …", "Starting selfie camera …", "Démarrage de la caméra selfie …", "Avvio fotocamera frontale …", "Iniciando cámara frontal …",
                "インカメラを起動中 …", "正在启动前置摄像头 …", "셀피 카메라 시작 중 …", "Запуск фронтальной камеры …" },
            ["flat.head.noface"] = new[] {
                "Kein Gesicht erkannt: schau aufs Display", "No face found: look at the screen", "Aucun visage détecté : regardez l'écran", "Nessun volto rilevato: guarda lo schermo", "No se detecta la cara: mira la pantalla",
                "顔が見つかりません: 画面を見てください", "未检测到面部：请看屏幕", "얼굴이 감지되지 않음: 화면을 보세요", "Лицо не найдено: смотрите на экран" },
            ["flat.head.unsupported"] = new[] {
                "Kopfsteuerung geht auf diesem Gerät nicht, du lenkst mit Tasten", "Head steering is not available on this device, using buttons", "Direction par la tête indisponible sur cet appareil, boutons utilisés", "Sterzo con la testa non disponibile su questo dispositivo, uso i pulsanti", "Dirección con la cabeza no disponible en este dispositivo, se usan botones",
                "この端末では頭操作が使えません。ボタン操作になります", "此设备不支持头部转向，改用按钮", "이 기기에서는 머리 조향을 쓸 수 없어 버튼을 사용합니다", "Управление головой недоступно на этом устройстве, используются кнопки" },
            // Web build on iPhone/iPad: the browser asks for the motion sensor only after a tap
            ["flat.tilt.tap"] = new[] {
                "Tippe auf den Bildschirm, um den Bewegungssensor zu erlauben", "Tap the screen to allow the motion sensor", "Touchez l'écran pour autoriser le capteur de mouvement", "Tocca lo schermo per consentire il sensore di movimento", "Toca la pantalla para permitir el sensor de movimiento",
                "画面をタップしてモーションセンサーを許可してください", "点击屏幕以允许使用运动传感器", "화면을 탭하여 모션 센서를 허용하세요", "Коснитесь экрана, чтобы разрешить датчик движения" },
            // Web build: sensor refused, missing, or the page is not https
            ["flat.tilt.unavailable"] = new[] {
                "Kein Bewegungssensor verfügbar (erlaubt? https?), du lenkst mit dem Stick", "No motion sensor available (allowed? https?), using the stick", "Capteur de mouvement indisponible (autorisé ? https ?), stick utilisé", "Sensore di movimento non disponibile (consentito? https?), uso lo stick", "Sensor de movimiento no disponible (¿permitido? ¿https?), se usa el stick",
                "モーションセンサーが使えません（許可？ https？）。スティック操作になります", "无法使用运动传感器（已允许？https？），改用摇杆", "모션 센서를 쓸 수 없어 스틱을 사용합니다 (허용? https?)", "Датчик движения недоступен (разрешён? https?), используется стик" },
            // {0} = angle from the calibrated centre, {1} = resulting steering in percent
            ["flat.live"] = new[] {
                "Neigung {0}°  →  Lenkung {1} %", "Tilt {0}°  →  steering {1} %", "Inclinaison {0}°  →  direction {1} %", "Inclinazione {0}°  →  sterzo {1} %", "Inclinación {0}°  →  dirección {1} %",
                "傾き {0}°  →  操作 {1} %", "倾斜 {0}°  →  转向 {1} %", "기울기 {0}°  →  조향 {1} %", "Наклон {0}°  →  руление {1} %" },
            // Options > Controls (VR and phone): rides the Starter Track alone to set up the steering
            ["flat.testdrive"] = new[] {
                "PROBEFAHRT", "TEST DRIVE", "ESSAI SUR ROUTE", "GIRO DI PROVA", "PRUEBA DE MANEJO",
                "試走", "试驾", "시험 주행", "ТЕСТ-ДРАЙВ" },
            // Back button of the options panel during a test drive (back to the main menu)
            ["testdrive.end"] = new[] {
                "PROBEFAHRT BEENDEN", "END TEST DRIVE", "TERMINER L'ESSAI", "TERMINA GIRO DI PROVA", "TERMINAR PRUEBA",
                "試走を終了", "结束试驾", "시험 주행 종료", "ЗАВЕРШИТЬ ТЕСТ-ДРАЙВ" },
            // {0} = name of the held extra (coloured), {1} = energy it gives when converted (phones: on-screen buttons)
            ["hud.item.flat"] = new[] {
                "{0}   +{1} Energie", "{0}   +{1} energy", "{0}   +{1} énergie", "{0}   +{1} energia", "{0}   +{1} energía",
                "{0}   エネルギー +{1}", "{0}   能量 +{1}", "{0}   에너지 +{1}", "{0}   +{1} энергии" },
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
