using System;
using UnityEngine;

namespace G03.Runtime
{
    // Original code-authored pixel art: one point-filtered atlas, no imported game artwork.
    internal static class RetroPitchArt
    {
        private const int Size = 1024;
        public const int SpriteWidth = 64, SpriteHeight = 48, FootPadding = 16;
        public const int ControlReadyFrame = 16, TackleFrame = 17, KickPlantFrame = 18, KickContactFrame = 19, KickFollowFrame = 20;
        private static Texture2D atlas;
        private static readonly int[] RunSpread = { 0, 2, 3, 2, 0, -2, -3, -2 };
        private static readonly int[] RunLift = { 0, 1, 3, 4, 2, 0, 0, 0 };
        public static Vector2 WhiteUV { get { return new Vector2(1023.5f / Size, 1023.5f / Size); } }
        public static Texture2D Atlas { get { if (!atlas) Build(); return atlas; } }

        private static readonly string[] Footballer = {
            "       hhhhhh       ",
            "      hHHHhhhh      ",
            "      hHHHhhhs      ",
            "      hssSSSss      ",
            "      hsSSSSsk      ",
            "       sSSSSs       ",
            "        ssss        ",
            "     dddwwdddd      ",
            "    dtttwwtttld     ",
            "   dtttttttttlld    ",
            "  sdttttttttlllds   ",
            " sSSdtttttttllldSSs ",
            " sSSdtttttttllldSSs ",
            " sSsdtttttttllldssS ",
            "  ss dttttttlld ss  ",
            "     dttttttlld     ",
            "     ddttttlldd     ",
            "     nnNnnNNnnn     ",
            "     nNNnnNNNnn     ",
            "     nNNn nNNnn     ",
            "     nNNn nNNnn     ",
            "     sSSs sSSss     ",
            "     sSSs sSSss     ",
            "     sSSs  sSSs     ",
            "     ssss  ssss     ",
            "     wwww  wwww     ",
            "     cccc  cccc     ",
            "     cccc  cccc     ",
            "     cccc  cccc     ",
            "    kkkkc  ckkkk    ",
            "   kkkKKk  kKKkkk   ",
            "   kkkkkk  kkkkkk   "
        };
        private static readonly string[] Keeper = {
            "        hhhhhh        ",
            "       hHHhhhhh       ",
            "       hsSSSssh       ",
            "       sSSSSSsk       ",
            "        sSSSss        ",
            "        sssss         ",
            "      ddwwwwdd        ",
            "     dttlttllld       ",
            "    dttlttttlldd      ",
            "   dttlttttttlldd     ",
            "  sdttttttttttlllds   ",
            " ss dtttttttttlld ss  ",
            "ssS dtttttttttlld SSs ",
            "ggg dtttttttttlld ggg ",
            "ggG dtttttttttlld Ggg ",
            "ggg  dtttttttlld  ggg ",
            "     ddttttlldd       ",
            "     nnNNNNnnnn       ",
            "     nNNnnNNNnn       ",
            "    nNNnn nNNNnn      ",
            "    nNNn   nNNnn      ",
            "   sSSss   sSSSss     ",
            "   sSSs     sSSss     ",
            "  sSSss     sSSSss    ",
            "  ssss       ssss     ",
            "  wwww       wwww     ",
            "  cccc       cccc     ",
            "  cccc       cccc     ",
            "  cccc       cccc     ",
            " kkkkc       ckkkk    ",
            "kkkKKk       kKKkkk   ",
            "kkkkkk       kkkkkk   "
        };

        public static Rect SpriteUV(int kit, int frame)
        {
            frame = Math.Max(0, Math.Min(KickFollowFrame, frame));
            return new Rect((512 + frame % 8 * 64) / (float)Size, (kit * 192 + frame / 8 * 64) / (float)Size,
                SpriteWidth / (float)Size, SpriteHeight / (float)Size);
        }

        private static void Build()
        {
            var pixels = new Color32[Size * Size];
            // B / Belirgin retro: sparse grain leaves player silhouettes readable.
            for (int y = 0; y < 512; y++)
                for (int x = 0; x < 512; x++)
                {
                    double worldX = -50 + x / 511.0 * 200;
                    bool light = ((int)Math.Floor(worldX / 11) & 1) == 0;
                    uint h = unchecked((uint)(x * 73856093 ^ y * 19349663));
                    h ^= h >> 13; h *= 1274126177u; h ^= h >> 16;
                    int grain = h % 5 == 0 ? (int)((h >> 8) % 5) - 2 : 0;
                    int red = (light ? 67 : 60) + grain;
                    int green = (light ? 140 : 130) + grain;
                    int blue = (light ? 67 : 61) + grain;
                    pixels[y * Size + x] = new Color32((byte)red, (byte)green, (byte)blue, 255);
                }
            for (int kit = 0; kit < 3; kit++)
                for (int frame = 0; frame <= KickFollowFrame; frame++) BakePlayer(pixels, kit, frame);
            pixels[Size * Size - 1] = Color.white;
            atlas = new Texture2D(Size, Size, TextureFormat.RGBA32, false) {
                name = "G03 original retro turf and player atlas",
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            atlas.SetPixels32(pixels);
            atlas.Apply(false, true);
        }

        private static void BakePlayer(Color32[] pixels, int kit, int frame)
        {
            string[] map = kit == 2 ? Keeper : Footballer;
            int origin = 512 + frame % 8 * 64;
            int originY = kit * 192 + frame / 8 * 64;
            if (kit == 2 && (frame == 5 || frame == 6))
            { BakeDive(pixels, origin, originY, frame == 6); return; }
            for (int row = 0; row < map.Length; row++)
                for (int col = 0; col < map[row].Length; col++)
                {
                    char c = map[row][col];
                    if (c == ' ') continue;
                    int x = (SpriteWidth - map[row].Length) / 2 + col;
                    int y = SpriteHeight - 1 - row;
                    if (kit == 0 && row >= 2 && row <= 5 && (c == 's' || c == 'S' || c == 'k')) c = 'h';
                    if(frame >= ControlReadyFrame)
                    {
                        if(frame==ControlReadyFrame)
                        {
                            if(row<20)y-=2;
                            else if(row<29){y-=1;x+=x<SpriteWidth/2?-1:1;}
                            if(row>=10&&row<=14&&(c=='s'||c=='S')){y+=2;x+=x<SpriteWidth/2?-1:1;}
                        }
                        else if(frame==TackleFrame)
                        {
                            if(row<20){y-=7;x+=3;}
                            else if(x>=SpriteWidth/2){x+=2;y=22+(int)Math.Round((y-27)*.10);}
                            else{x-=3;y-=2;}
                        }
                        else
                        {
                            if(row>=20&&x>=SpriteWidth/2)
                            {
                                x=35+(int)Math.Round((x-35)*.75);
                                y=frame==KickPlantFrame?20+(int)Math.Round((y-27)*.28):
                                    frame==KickContactFrame?23+(int)Math.Round((y-27)*.10):26+(int)Math.Round((y-27)*.10);
                            }
                            else if(row<18)
                            {
                                x+=frame==KickPlantFrame?-1:frame==KickContactFrame?1:2;
                                y+=frame==KickPlantFrame?-1:0;
                                if(row>=10&&row<=14&&(c=='s'||c=='S'))
                                    y+=x<SpriteWidth/2?2:-1;
                            }
                        }
                    }
                    else if(frame >= 8)
                    {
                        // Eight authored poses share a planted-foot pivot. The renderer advances them by
                        // distance travelled, so standing actors do not jog and faster runners do not skate.
                        int phase=frame-8;
                        bool left=x<SpriteWidth/2;
                        int half=(phase+(left?0:4))%8;
                        if(row>=20)
                        {
                            x+=(left?1:-1)*RunSpread[phase];
                            y+=RunLift[half];
                            // Keep the supporting boot anchored while the other foot clears the ground.
                            if(row>=29&&RunLift[half]==0)y=SpriteHeight-1-row;
                        }
                        else
                        {
                            y+=(phase==1||phase==2||phase==5||phase==6)?1:0;
                            if(row>=10&&row<=14&&(c=='s'||c=='S'))
                            { x+=(left?-1:1)*RunSpread[phase]/2;y+=(left?1:-1)*RunSpread[phase]/2; }
                        }
                    }
                    else if (frame >= 1 && frame <= 3)
                    {
                        int stride = frame == 1 ? -1 : frame == 3 ? 1 : 0;
                        if (row >= 20)
                        {
                            bool left = x < SpriteWidth / 2;
                            x += (left ? 1 : -1) * stride * 3;
                            y += left ? Math.Max(0, stride) * 3 : Math.Max(0, -stride) * 3;
                        }
                        else
                        {
                            y += frame == 2 ? 1 : 0;
                            if (row >= 10 && row <= 14 && (c == 's' || c == 'S'))
                                y += (x < SpriteWidth / 2 ? 1 : -1) * stride * 2;
                        }
                    }
                    else if (kit != 2 && frame >= 4)
                    {
                        if (row >= 20 && x >= SpriteWidth / 2)
                        {
                            // Back-facing striker: the striking leg goes up-screen towards the ball.
                            x = 35 + (int)Math.Round((x - 35) * .7);
                            y = frame == 4 ? y - 2 : frame == 5 ? 23 + (int)Math.Round((y - 27) * .1) :
                                frame == 6 ? 25 + (int)Math.Round((y - 27) * .15) : y + 2;
                        }
                        else if (row < 18) x += frame == 4 ? -1 : 1;
                    }
                    else if (kit == 2 && frame == 4)
                    {
                        if (row < 20) y -= 5;
                        else { y -= 2; x += x < SpriteWidth / 2 ? -2 : 2; }
                    }
                    else if (kit == 2 && frame == 7)
                    {
                        // Standing recovery with both gloves tucked around the captured ball.
                        if(row>=11&&row<=15)
                        {
                            if(c=='g'||c=='G')x=SpriteWidth/2+(x<SpriteWidth/2?-4:4)+(x%2);
                            else if(c=='s'||c=='S')x=SpriteWidth/2+(x<SpriteWidth/2?-6:6);
                        }
                    }
                    if (x >= 0 && x < SpriteWidth && y >= 0 && y < SpriteHeight)
                        pixels[(originY + y) * Size + origin + x] = ColorFor(c, kit);
                }
            if (kit == 0)
            {
                string[] number = { "0100111", "1100101", "0100101", "0100101", "1110111" };
                for (int y = 0; y < 5; y++)
                    for (int x = 0; x < 7; x++)
                        if (number[y][x] == '1')
                        {
                            int lean = frame >= 4 && frame <= 7 ? frame == 4 ? -1 : 1 : 0;
                            int phase=frame-8;
                            int bob = frame == 2 || frame>=8&&(phase==1||phase==2||phase==5||phase==6) ? 1 : 0;
                            if(frame==ControlReadyFrame)bob=-2;
                            else if(frame==TackleFrame){lean=3;bob=-7;}
                            else if(frame==KickPlantFrame){lean=-1;bob=-1;}
                            else if(frame==KickContactFrame)lean=1;
                            else if(frame==KickFollowFrame){lean=2;bob=0;}
                            pixels[(originY + 35 - y + bob) * Size + origin + 28 + x + lean] = RetroUI.Hex(0xF6E4BD);
                        }
            }
        }

        private static void BakeDive(Color32[] pixels, int origin, int originY, bool caught)
        {
            // Side-on, stretched silhouette; its glove contact anchor is (58, 24).
            PixelStroke(pixels, origin, originY, 29, 25, 17, 31, 5, 'n');
            PixelStroke(pixels, origin, originY, 17, 31, 7, caught ? 30 : 34, 3, 'c');
            PixelStroke(pixels, origin, originY, 6, caught ? 30 : 34, 3, caught ? 30 : 34, 3, 'k');
            PixelStroke(pixels, origin, originY, 28, 22, 17, 17, 5, 'n');
            PixelStroke(pixels, origin, originY, 17, 17, 6, caught ? 18 : 13, 3, 'c');
            PixelStroke(pixels, origin, originY, 6, caught ? 18 : 13, 3, caught ? 18 : 13, 3, 'k');
            PixelStroke(pixels, origin, originY, 27, 24, 39, 24, 9, 'd');
            PixelStroke(pixels, origin, originY, 28, 25, 39, 25, 6, 't');
            PixelStroke(pixels, origin, originY, 30, 28, 39, 28, 2, 'l');
            PixelStroke(pixels, origin, originY, 36, 28, 46, 31, 3, 't');
            PixelStroke(pixels, origin, originY, 46, 31, 56, 26, 3, 'S');
            PixelStroke(pixels, origin, originY, 36, 21, 46, 18, 3, 't');
            PixelStroke(pixels, origin, originY, 46, 18, 57, 22, 3, 'S');
            PixelStroke(pixels, origin, originY, 43, 25, 48, 25, 7, 's');
            PixelStroke(pixels, origin, originY, 44, 27, 47, 27, 4, 'h');
            PixelStroke(pixels, origin, originY, 46, 24, 49, 24, 3, 'S');
            PixelStroke(pixels, origin, originY, 57, caught ? 25 : 27, 60, 25, 4, 'G');
            PixelStroke(pixels, origin, originY, 57, caught ? 23 : 21, 60, 23, 4, 'g');
        }

        private static void PixelStroke(Color32[] pixels, int ox, int oy, int x1, int y1, int x2, int y2, int width, char color)
        {
            int steps = Math.Max(Math.Abs(x2 - x1), Math.Abs(y2 - y1)) + 1;
            for (int i = 0; i <= steps; i++)
            {
                int x = (int)Math.Round(x1 + (x2 - x1) * i / (double)steps);
                int y = (int)Math.Round(y1 + (y2 - y1) * i / (double)steps);
                for (int dy = -width / 2; dy <= width / 2; dy++)
                    for (int dx = -width / 2; dx <= width / 2; dx++)
                        if (x + dx >= 0 && x + dx < SpriteWidth && y + dy >= 0 && y + dy < SpriteHeight)
                            pixels[(oy + y + dy) * Size + ox + x + dx] = ColorFor(color, 2);
            }
        }

        private static Color32 ColorFor(char c, int kit)
        {
            switch (c)
            {
                case 'h': return RetroUI.Hex(0x34251F);
                case 'H': return RetroUI.Hex(0x5F4230);
                case 's': return RetroUI.Hex(0xAB7654);
                case 'S': return RetroUI.Hex(0xDFAC7E);
                case 'w': return RetroUI.Hex(0xF4E9D0);
                case 'k': return RetroUI.Hex(0x242A2C);
                case 'K': return RetroUI.Hex(0x677073);
                case 'n': return kit == 2 ? RetroUI.Hex(0x1E3D33) : RetroUI.Hex(0x222C39);
                case 'N': return kit == 2 ? RetroUI.Hex(0x345F45) : RetroUI.Hex(0x3F5060);
                case 'c': return kit == 0 ? RetroUI.Hex(0xDCC9A3) : kit == 1 ? RetroUI.Hex(0xDBE7ED) : RetroUI.Hex(0x315D3C);
                case 'g': return RetroUI.Hex(0xB7C9C7);
                case 'G': return Color.white;
                case 'd': return kit == 0 ? RetroUI.Hex(0x63283B) : kit == 1 ? RetroUI.Hex(0x245383) : RetroUI.Hex(0x967323);
                case 'l': return kit == 0 ? RetroUI.Hex(0xC45663) : kit == 1 ? RetroUI.Hex(0x65A4D2) : RetroUI.Hex(0xF6D96B);
                default: return kit == 0 ? RetroUI.Hex(0x9E3345) : kit == 1 ? RetroUI.Hex(0x327BC1) : RetroUI.Hex(0xE3B634);
            }
        }
    }
}
