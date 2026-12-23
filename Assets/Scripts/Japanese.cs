using System.Collections.Generic;

namespace Sunspire
{
    public partial class Canvas
    {
        protected bool japanese;
        static readonly Dictionary<string,string> Japanese=new Dictionary<string,string> {
            {"CLICK A SLOT THEN A REPLACEMENT    /    WALK AWAY TO SKIP","交換する枠を選び、次に新しい魔法をクリック / 離れると中止"},
            {"REPLACE","交換元"},
            {"WITH","交換先"},
            {"SFX ON","効果音 オン"},
            {"SFX OFF","効果音 オフ"},
            {"LEFT / RIGHT  VOLUME      ENTER  MUTE","左右で音量調整    ENTERで消音切替"},
            {"CONTROLS","操作方法"},
            {"CLICK OR ENTER TO CONFIRM    /    ARROWS TO SELECT    /    ESC TO QUIT","クリックかENTERで決定    /    矢印で選択    /    ESCで終了"},
            {"MOVE","移動"},
            {"SPELLS","魔法"},
            {"AUTO AIM","自動照準"},
            {"LEFT CLICK TO CAST","左クリックで発動"},
            {"CLICK A SLOT THEN A SPELL    /    EQUIPPED SPELLS SWAP","枠を選んで魔法をクリック / 装備中の魔法は入れ替え"},
            {"LEFT / RIGHT   SLOT       UP / DOWN   SPELL","左右で枠を選択    /    上下で魔法を変更"},
            {"ENTER  LAN LOBBY","ENTER  LANロビー"},
            {"ENTER  START","ENTER  開始"},
            {"MAIN MENU","メインメニュー"},
            {"SETTINGS","設定"},
            {"CONTROLS / SOUND / LANGUAGE","操作・音量・言語"},
            {"BACK","戻る"},
            {"ESC  BACK","ESC 戻る"},
            {"BLOCK","防御"},
            {"MISS","失敗"},
            {"NO RESPONSE FROM SERVER","サーバーが応答しません"},
            {"FRAGMENT","欠片"},
            {"FALLEN","戦闘不能"},
            {"FIREBALL","火球"},
            {"FLAME","火炎"},
            {"FROST","冷気"},
            {"SHARD","氷片"},
            {"STRIKE","落雷"},
            {"WARD","結界"},
            {"SUNSPIRE ARENA","サンスパイア闘技場"},
            {"P1  /  AZURE","P1 / アズール"},
            {"CPU  /  EMBER","CPU / エンバー"},
            {"P2  /  EMBER","P2 / エンバー"},
            {"CHOOSE A MODE","モード選択"},
            {"VS CPU","CPU対戦"},
            {"CAMPAIGN","物語"},
            {"LAN / ONLINE","LAN / オンライン"},
            {"ONE PLAYER / TRAINING","ひとりで練習"},
            {"THE SHATTERED COURTYARD","砕けた中庭"},
            {"TWO DEVICES / PHP SERVER","端末2台 / PHPサーバー"},
            {"HOVER / CLICK   PLAY     ARROWS / ENTER     ESC   QUIT","クリックで決定    矢印で選択    ENTER 決定    ESC 終了"},
            {"CAMPAIGN / LAN","物語 / LAN"},
            {"ROOM CODE","ルームコード"},
            {"GIVE YOUR GUEST THIS CODE AND THE LAN ADDRESS","コードとLANアドレスをゲストに伝えてください"},
            {"SHARE THE SERVER ADDRESS AND ROOM CODE","サーバーアドレスとコードを共有してください"},
            {"SEE THE PHP SERVER WINDOW FOR YOUR LAN ADDRESS","LANアドレスはPHPサーバーの画面に表示されます"},
            {"ESC   CANCEL","ESC 中止"},
            {"SERVER ADDRESS","サーバーアドレス"},
            {"ROOM / BLANK TO CREATE","ルーム / 空欄で作成"},
            {"TWO PCS / SAME NETWORK","同じLAN内のPC 2台"},
            {"HOST  AZURE    GUEST  EMBER","ホスト 青 / ゲスト 赤"},
            {"PLAYER PASS / ONLINE","オンライン用パス"},
            {"START LAN.CMD ON THE HOST PC FIRST","ホスト側で先にSTART LAN.CMDを実行"},
            {"LAN  LEAVE PASS EMPTY    ONLINE  GET PASS AT /WIZARD.HTML","LANはパス不要  オンラインは /WIZARD.HTML で取得"},
            {"ENTER  CREATE ROOM","ENTER  作成"},
            {"ENTER  JOIN ROOM","ENTER  参加"},
            {"TAB  SWITCH FIELD    CTRL-A  CLEAR    ESC  BACK","TAB 項目切替    CTRL-A 消去    ESC 戻る"},
            {"CLASH","相殺"},
            {"REROLL","変更"},
            {"SANCTUM","聖域"},
            {"OUTER GATE","外門"},
            {"IGNIS","イグニス"},
            {"SOUTH","南へ"},
            {"EAST","東へ"},
            {"WAVE ","襲撃 "},
            {"SEAL THE RIFT","裂け目を封じろ"},
            {"THE FIRST SHARD","最初の欠片"},
            {"1 GOBLIN LEFT","ゴブリン 残り1体"},
            {" GOBLINS LEFT","体残存"},
            {"ROUND ","ラウンド "},
            {"ESC  MENU","ESC メニュー"},
            {"ESC  PAUSE","ESC 一時停止"},
            {"AZURE","アズール"},
            {"EMBER","エンバー"},
            {"UP","上"},
            {"LEFT","左"},
            {"DOWN","下"},
            {"RIGHT","右"},
            {"SLOT 1","魔法 1"},
            {"SLOT 2","魔法 2"},
            {"SLOT 3","魔法 3"},
            {"AUTO AIM 1","自動照準 1"},
            {"AUTO AIM 2","自動照準 2"},
            {"AUTO AIM 3","自動照準 3"},
            {"MATCH CONTINUES","対戦は進行中"},
            {"PAUSED","一時停止"},
            {"RESUME","再開"},
            {"EXIT TO MAIN MENU","メインメニューに戻る"},
            {"PRESS KEY","入力待ち"},
            {"ARROW KEYS ALSO MOVE","矢印キーでも移動可能"},
            {"A-Z OR 0-9 EXCEPT M    /    ESC CANCEL","英数字を入力（M以外） / ESC 取消"},
            {"SELECT A KEY TO REMAP    /    DUPLICATES SWAP","変更する項目を選択 / 使用中のキーは入れ替え"},
            {"ESC  RESUME     M  MAIN MENU     LEFT CLICK  CAST","ESC 再開    M メニュー    左クリックで魔法"},
            {"READY   ","開始まで "},
            {"RIGHT MOVE   /   HOLD SLOT TO CHARGE   /   LEFT CAST","右で移動 / 長押しで溜める / 左で発射"},
            {"YOU ARE P","自分はP"},
            {"   /   HOLD SLOT FOR FIREBALL"," / 火球は長押し"},
            {"TOUCH A PORTAL TO REROLL THE SELECTED SLOT","ポータルに触れると選択中の魔法が変化"},
            {"DUEL!","開始！"},
            {"DRAW","引き分け"},
            {"ROUND WON","ラウンド勝利"},
            {"ROUND LOST","ラウンド敗北"},
            {" WINS ROUND","が先取"},
            {"VICTORY","勝利"},
            {"DEFEAT","敗北"},
            {" WINS!","の勝利！"},
            {"WINS ","勝利数 "},
            {"WAITING FOR RIVAL","対戦相手を待っています"},
            {"ENTER   REMATCH","ENTER 再戦"},
            {"M   MAIN MENU","M メニュー"},
            {"HOLD TO CHARGE. FIREBALL KNOCKS GOBLINS BACK.","長押しで溜め、離して発射。ゴブリンを吹き飛ばす。"},
            {"HOLD LEFT CLICK TO BURN ENEMIES OVER TIME.","左クリック長押しで炎を放ち、火傷で継続ダメージ。"},
            {"HOLD LEFT CLICK TO SLOW ENEMIES FOR ONE SECOND.","左クリック長押しで冷気を放ち、敵を1秒間減速。"},
            {"SHARDS CAUSE BLEEDING AND INTERCEPT ROCKS.","氷片で敵を出血させる。岩の迎撃も可能。"},
            {"CALL LIGHTNING ON A GROUP BEHIND COVER.","障害物の裏にいる敵にも雷を落とせる。"},
            {"BLOCK ATTACKS FOR A LITTLE UNDER A SECOND.","短時間、攻撃を防ぐ。"},
            {"01    /    THE OUTER GATE","01 / 外門"},
            {"02    /    THE SHATTERED SANCTUM","02 / 砕けた聖域"},
            {"SOLO","ソロ"},
            {"LAN CO-OP","LAN 協力"},
            {"TWO PCS / ONE NETWORK","同じLAN内のPC 2台"},
            {"HOST CHOOSES LEVEL    /    GUEST PLAYS EMBER","ホストがステージを選択 / ゲストはエンバー"},
            {"CLICK WIZARD OR USE LEFT / RIGHT","魔法使いをクリック、または左右で変更"},
            {"1   OUTER GATE      2   SANCTUM","1  外門          2  聖域"},
            {"SANCTUM LOCKED    /    CLEAR THE OUTER GATE","外門をクリアすると聖域が解放されます"},
            {"UP / DOWN   MODE       ENTER   SPELLS       ESC   BACK","上下 モード      ENTER 魔法選択      ESC 戻る"},
            {"CHOOSE THREE SPELLS","魔法を3つ選択"},
            {"CLICK SLOT TO CHANGE SPELL   /   ARROWS TO SELECT","クリックで魔法変更 / 矢印で選択"},
            {"ENTER   LAN LOBBY       ESC   BACK","ENTER LANロビー      ESC 戻る"},
            {"ENTER   START       ESC   BACK","ENTER 開始      ESC 戻る"},
            {"REVIVE ","蘇生 "},
            {"BACK AT GATE","門で復帰"},
            {"CROSS","通過"},
            {"ALLY","味方"},
            {"REVIVE","蘇生"},
            {"FOE","敵"},
            {"REVIVE PARTNER    /    ","仲間を蘇生 / "},
            {"USE PILLARS TO BLOCK ROCKS    /    DODGE RED ATTACKS","柱で岩を防ぎ、赤い攻撃を避けよう"},
            {"LAST WAVE   /   DEFEAT THE GOBLINS TO BREAK THE SEAL","最終波 / ゴブリンを倒して封印を解こう"},
            {"SELECT SLOT / REPLACE","選択 / 交換"},
            {"WALK AWAY TO SKIP","離れてスキップ"},
            {"FOLLOW THE CAUSEWAY SOUTH TO IGNIS","南の道を進み、イグニスのもとへ"},
            {"SPELL SWAPPED    /    GO EAST","魔法交換完了 / 東へ"},
            {"GO EAST    /    OPTIONAL SPELL SWAP AT THE PORTAL","東へ進もう / ポータルで魔法交換可能"},
            {"RECOVER THE SHARD AT THE EAST EXIT","東の出口で欠片を回収しよう"},
            {"RESCUE YOUR PARTNER OR WAIT FOR THE TIMER","仲間を助けるか時間切れまで待とう"},
            {"WAITING FOR PARTNER AT THE GATE","門で仲間を待っています"},
            {"YOUR PARTNER CAN BRING YOU THROUGH THE GATE","仲間が門を通れば復帰できます"},
            {"THE SHATTERED SANCTUM","砕けた聖域"},
            {"THE OUTER GATE","外門"},
            {"THE RIFT IS SEALED","裂け目を封じた"},
            {"PARTY FALLEN","全滅"},
            {"THE SHARD IS HOT. IGNIS IS CLOSE.","欠片が熱い。イグニスは近い。"},
            {"OUR DUEL SHATTERED THE WARDSTONE!","決闘で守護石が砕けた！"},
            {"IGNIS FALLS. THE WARDSTONE BURNS BLUE.","イグニスが倒れ、守護石が青く輝く。"},
            {"THE RIFT STILL BURNS.","裂け目はまだ燃えている。"},
            {"CROSS THE CAUSEWAY AND USE THE PILLARS TO BLOCK HIS FIRE.","南へ進み、柱に隠れて炎を防ごう。"},
            {"GET THE SHARD BACK FROM THE GOBLINS.","ゴブリンから欠片を取り戻そう。"},
            {"AZURE   /   EMBER! TRUCE UNTIL WE SEAL THAT RIFT.","アズール / エンバー！裂け目を封じるまで休戦だ。"},
            {"THE ACADEMY IS SAFE.","学院は救われた。"},
            {"EMBER   /   LET US CALL THAT DUEL A DRAW.","エンバー / 決闘は引き分けにしよう。"},
            {"RETRY FROM THE START OF THIS LEVEL WITH FULL HP.","体力を全回復してステージの最初から再挑戦。"},
            {"ENTER   CONTINUE      ESC   LEAVE","ENTER 続ける      ESC 戻る"},
            {"ENTER   REPLAY BOSS      ESC   LEAVE","ENTER 再戦      ESC 戻る"},
            {"ENTER   RETRY LEVEL      ESC   LEAVE","ENTER 再挑戦      ESC 戻る"},
            {"DIVE","急降下"},
            {"BREATH","火炎"},
            {"METEORS","隕石"},
            {"VOLLEY","連射"},
            {"   /   PHASE "," / 段階 "},
            {"CHECK THE SERVER ADDRESS","サーバーアドレスを確認してください"},
            {"USE THE HOST PC LAN ADDRESS","ホストのLANアドレスを入力してください"},
            {"ENTER ALL SIX LETTERS OR DIGITS","英数字6文字を入力してください"},
            {"USE WSS FOR ONLINE PLAY","オンラインにはWSSが必要です"},
            {"ENTER ALL 12 CHARACTERS OF YOUR PLAYER PASS","パスを12文字すべて入力してください"},
            {"PLAYER PASSES REQUIRE WSS","パスの使用にはWSSが必要です"},
            {"CONNECTING","接続中"},
            {"GET A NEW PLAYER PASS AT YOUR SERVER /WIZARD.HTML","サーバーの /WIZARD.HTML でパスを再取得"},
            {"SESSION ENDED / SIGN IN AGAIN","セッション終了 / 再ログインしてください"},
            {"TOO MANY ATTEMPTS / TRY AGAIN LATER","試行回数超過 / しばらくしてから再試行"},
            {"ROOM UNAVAILABLE / CHECK CAMPAIGN CODE","ルームなし / 物語用コードを確認してください"},
            {"ROOM UNAVAILABLE / CHECK CODE AND GET A NEW PASS IF ONLINE","コードを確認し、オンライン用パスを再取得"},
            {"YOUR PARTNER LEFT","仲間が退出しました"},
            {"YOUR OPPONENT LEFT","相手が退出しました"},
            {"SERVER REFUSED THIS CONNECTION","接続が拒否されました"},
            {"WAITING FOR PARTNER","仲間を待っています"},
            {"SERVER DISCONNECTED","接続が切断されました"},
            {"CANNOT CONNECT / CHECK SERVER AND PORT","サーバーとポートを確認してください"},
            {"INCOMPATIBLE SERVER","サーバーに互換性がありません"},
            {"SLOT ","魔法 "},
            {" SHARD","欠片"},
        };
        protected string Tr(string s)
        {
            string result;
            return japanese && Japanese.TryGetValue(s,out result)?result:s;
        }
        // The atlas contains only the characters used by the game, in Unicode order.
        static readonly string JapaneseChars=BuildChars();
        static string BuildChars()
        {
            var set=new SortedSet<char>("日本語");
            foreach(string line in Japanese.Values) foreach(char c in line) if(c>127) set.Add(c);
            return new string(new List<char>(set).ToArray());
        }
        void JapaneseText(string s,int x,int y,int color,int scale,bool center)
        {
            int size=scale==1?13:scale==2?16:22;
            int width=0;
            foreach(char c in s) width+=c>127?size:size/2;
            if(center) x-=width/2;
            y+=(7*scale-size)/2;
            Art atlas=art["Japanese"];
            int row=scale==1?0:scale==2?13:29;
            foreach(char c in s) {
                int id=c>127?95+JapaneseChars.IndexOf(c):c-32;
                int advance=c>127?size:size/2;
                if(id>0) for(int j=0;j<size;j++) for(int i=0;i<advance;i++) {
                    int a=(int)((uint)atlas.pixels[(id/32*51+row+j)*atlas.w+id%32*22+i]>>24);
                    if(a==0) continue;
                    int px=ScreenX(x+i),py=ScreenY(y+j);
                    if(px<0 || py<0 || px>=W || py>=H) continue;
                    int pos=py*W+px, bg=pixels[pos];
                    int r=((color>>16&255)*a+(bg>>16&255)*(255-a))/255;
                    int g=((color>>8&255)*a+(bg>>8&255)*(255-a))/255;
                    int b=((color&255)*a+(bg&255)*(255-a))/255;
                    pixels[pos]=unchecked((int)0xff000000)|(r<<16)|(g<<8)|b;
                }
                x+=advance;
            }
        }
    }
}
