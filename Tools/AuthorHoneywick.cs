// Run with Unity Pipeline run_script in a saved EnterLobby scene.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Honeywick
{
    public static class AuthorHoneywick
    {
        const string Root=ProjectAssetPaths.Root;
        const int ink=0x51384a, dark=0x75494a, wood=0xa6674f, light=0xd99763, sun=0xffcf80,
            paper=0xffedbe, cream=0xfff6d7, red=0xd95758, blue=0x547c91, sea=0x76ced1, leaf=0x548750,
            lime=0x92bd59, pine=0x426557, stone=0xa59588, grey=0x79737b, shadow=0x99ac59;
        static readonly System.Random rand=new System.Random(315);
        static int R(int n)=>rand.Next(n);
        static Texture2D tex;
        static Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();
        static Transform root,garden;
        static Tilemap ground,water,soil;
        static List<Transform> residents=new List<Transform>(),smoke=new List<Transform>(),spray=new List<Transform>(),bugs=new List<Transform>();
        static NPC template;
        static HoneywickLife life;
        static void Start(int w,int h)
        {
            tex=new Texture2D(w,h,TextureFormat.RGBA32,false);
            tex.SetPixels32(new Color32[w*h]);
        }
        static Color32 ColorOf(int c)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
        static void B(int x,int y,int w,int h,int c)
        {
            var col=ColorOf(c);
            for(int j=Math.Max(y,0);j<Math.Min(y+h,tex.height);j++)
                for(int i=Math.Max(0,x);i<Math.Min(x+w,tex.width);i++)tex.SetPixel(i,tex.height-1-j,col);
        }
        static void O(int x,int y,int rx,int ry,int c)
        {
            for(int i=-ry;i<=ry;i++)
            {
                int dx=(int)Math.Round(rx*Math.Sqrt(1-(double)i*i/(ry*ry)));
                B(x-dx,y+i,dx*2+1,1,c);
            }
        }
        static void L(int x,int y,int xx,int yy,int c,int w=1)
        {
            int n=Math.Max(Math.Abs(xx-x),Math.Abs(yy-y));
            for(int i=0;i<=n;i++)B(x+(xx-x)*i/n,y+(yy-y)*i/n,w,w,c);
        }
        static void Save(string name)
        {
            string file=ProjectAssetPaths.Art("Honeywick", name);
            System.IO.File.WriteAllBytes(file,tex.EncodeToPNG());Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);
            var t=(TextureImporter)AssetImporter.GetAtPath(file);
            t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;
            t.spritePixelsPerUnit=16;t.filterMode=FilterMode.Point;t.textureCompression=TextureImporterCompression.Uncompressed;
            t.mipmapEnabled=false;t.alphaIsTransparency=true;t.wrapMode=TextureWrapMode.Clamp;
            t.SaveAndReimport();
            sprites[name]=AssetDatabase.LoadAssetAtPath<Sprite>(file);
        }
        static Texture2D font;
        static void Label(string word,int cx,int y,int c)
        {
            int x=cx-word.Length*3;
            foreach(char ch in word)
            {
                int id=ch-32;
                for(int j=0;j<7;j++)for(int i=0;i<5;i++)
                    if(font.GetPixel(id%16*6+i,47-id/16*8-j).a>.5f)B(x+i,y+j,1,1,c);
                x+=6;
            }
        }
        static void Window(int x,int y,int trim)
        {
            B(x-2,y-2,18,19,dark);B(x,y,14,15,ink);B(x+1,y+1,12,13,sun);
            B(x+1,y+1,12,4,0xf4a959);B(x+2,y+6,2,5,cream);
            B(x+6,y,2,15,dark);B(x,y+6,14,2,dark);
            foreach(int side in new[]{-5,14}){B(x+side,y,5,16,dark);B(x+side+1,y+1,3,13,trim);}
            B(x-3,y+15,20,3,wood);B(x-3,y+15,20,1,sun);
            for(int i=0;i<8;i++){B(x+i*2,y+13+R(3),3,3,leaf);B(x+i*2,y+12+R(2),2,2,i%2==0?red:paper);}
        }
        static void Door(int x,int y)
        {
            O(x,y+6,9,8,dark);B(x-9,y+6,19,18,dark);B(x-7,y+6,15,18,ink);
            O(x,y+6,7,6,ink);O(x,y+6,6,5,wood);B(x-6,y+6,13,17,wood);
            for(int i=-5;i<=5;i+=3)B(x+i,y+6,1,17,dark);
            B(x-4,y+3,9,7,dark);B(x-3,y+4,7,5,sun);B(x,y+4,1,5,dark);
            B(x+3,y+14,2,2,sun);B(x-11,y+23,23,3,stone);B(x-11,y+23,23,1,paper);
        }
        static void Roof(int cx,int y,int width,int rows,int hi,int mid,int low)
        {
            for(int j=0;j<rows;j++)
            {
                int w=width-4*(rows-j-1), x=cx-w/2, top=y+j*5;
                B(x-1,top,w+2,8,ink);B(x,top,w,6,low);B(x,top,w,2,hi);
                for(int a=x+(j%2)*3;a<x+w-5;a+=6)
                {
                    B(a,top+1,5,4,R(6)==0?low:mid);
                    B(a+1,top+1,3,1,hi);B(a+1,top+5,3,1,mid);
                }
            }
            B(cx-width/2,y+rows*5+1,width,2,dark);
        }
        static void House(string name,string sign,int hi,int mid,int low,int walls,bool hall=false)
        {
            Start(96,104);
            O(48,98,44,4,shadow);
            B(9,54,78,42,dark);B(11,55,74,38,walls);
            for(int y=58;y<94;y+=6)
            {
                B(12,y,72,1,0xd5a57b);
                for(int i=0;i<5;i++)B(12+R(66),y+2,4,1,0xf9d497);
            }
            for(int i=10;i<86;i+=7){B(i,90,6,6,stone);B(i,90,6,1,paper);}
            foreach(int x in new[]{10,35,59,82}){B(x,55,4,39,dark);B(x+1,55,2,38,wood);}
            Window(18,68,mid);Window(65,68,mid);Door(48,72);
            B(69,22,11,24,dark);B(70,23,8,22,wood);B(68,19,13,5,ink);B(69,19,11,3,light);
            Roof(48,27,92,6,hi,mid,low);
            if(hall)
            {
                B(34,9,28,38,dark);B(36,12,24,34,paper);Roof(48,1,36,3,hi,mid,low);
                O(48,29,11,11,dark);O(48,29,9,9,sun);O(48,29,8,8,cream);
                for(int i=-1;i<=1;i+=2){B(48+i*7,28,1,2,ink);B(48,29+i*7,1,1,ink);}
                L(48,29,48,23,ink);L(48,29,53,31,ink);O(48,29,1,1,dark);
            }
            else
            {
                for(int j=0;j<13;j++){B(48-j,32+j,j*2+1,2,ink);B(48-j,33+j,j*2+1,2,walls);}
                B(37,45,23,6,wood);O(48,43,5,5,dark);O(48,43,4,4,sun);
                B(48,39,1,9,dark);B(44,43,9,1,dark);
            }
            if(sign.Length>0)
            {
                int w=sign.Length*6+6;
                B(48-w/2,54,w,13,ink);B(49-w/2,55,w-2,11,dark);Label(sign,48,57,paper);
                for(int i=0;i<10;i++)
                {
                    int x=13+7*i;B(x,48,7,5,i%2==0?mid:paper);O(x+3,53,3,2,i%2==0?mid:paper);
                }
            }
            else
            {
                L(20,56,46,62,dark);L(46,62,76,56,dark);
                for(int i=0;i<7;i++)O(24+i*8,63-Math.Abs(3-i)*2,2,2,i%2==0?mid:cream);
            }
            Save(name);
        }
        static void Mill()
        {
            Start(80,106);O(40,99,37,5,shadow);
            for(int j=0;j<67;j++)
            {
                int w=15+j/5;B(40-w,j+29,w*2,1,dark);B(42-w,j+29,w*2-4,1,paper);
                B(42-w,j+29,5,1,0xe9b579);
                if(j%6==0)B(36+R(w-8),j+29,5,2,0xd8af80);
            }
            B(12,67,56,5,wood);B(10,65,60,3,dark);
            for(int x=12;x<=68;x+=7)B(x,57,2,10,dark);
            B(10,57,60,2,wood);Roof(40,9,53,5,0xf6a978,0xc46350,0x923f4c);Door(40,72);
            Save("mill");
            Start(80,80);
            for(int k=0;k<4;k++)
            {
                for(int a=0;a<=37;a++)for(int b=-1;b<=(a<9?1:7);b++)
                {
                    int col=b<=0||b==7||a%7==2?dark:b==1?light:paper;
                    int x=a,y=b;for(int j=0;j<k;j++){int tmp=x;x=-y;y=tmp;}
                    B(40+x,40+y,1,1,col);
                }
            }
            O(40,40,5,5,ink);O(40,40,4,4,wood);O(40,40,2,2,sun);Save("sails");
        }
        static void Stand(string name,int color,bool fruit)
        {
            Start(62,53);O(31,48,30,4,shadow);
            for(int i=5;i<=55;i+=50){B(i,7,4,40,dark);B(i+1,7,1,40,light);}
            B(4,32,55,15,dark);
            for(int i=5;i<57;i+=5)B(i,34,4,11,wood);
            B(3,32,57,3,light);B(7,38,49,2,sun);
            for(int i=0;i<3;i++)
            {
                int x=7+i*17;B(x,27,15,6,dark);
                for(int j=0;j<7;j++)
                {
                    int xx=x+2+j%4*3, yy=28-j/4*3;
                    O(xx,yy,2,fruit?2:3,fruit?new[]{red,lime,sun}[i]:new[]{light,sun,0xdb8851}[i]);
                    B(xx,yy-1,1,1,cream);
                }
            }
            for(int i=0;i<10;i++)
            {
                int x=1+i*6,c=i%2==0?color:paper;
                B(x,4,6,13,c);B(x,5,6,2,cream);O(x+3,18,3,3,dark);O(x+3,17,3,3,c);
            }
            B(1,2,60,2,dark);Save(name);
        }
        static void Resident(string name,int coat,int fur,int type)
        {
            Start(24,28);
            for(int x=4;x<20;x+=13)
            {
                int h=type==1?6:3;
                O(x,8,3,h,ink);O(x,8,2,h-1,fur);B(x,6,1,3,0xf2a19b);
            }
            for(int i=6;i<=14;i+=8){B(i,22,5,5,ink);B(i+1,23,3,3,fur);}
            O(11,19,8,5,ink);O(11,19,7,4,coat);B(9,18,5,5,paper);
            O(11,12,9,7,ink);O(11,12,8,6,fur);O(11,15,5,3,cream);
            for(int x=7;x<16;x+=8){B(x,11,2,3,ink);B(x-1,14,2,1,0xf6a497);}
            B(11,14,2,1,ink);B(6,18,11,2,coat);
            if(type==2){B(3,7,17,2,dark);O(11,5,7,3,sun);B(4,6,15,2,light);}
            if(type==3){O(11,5,6,4,paper);O(6,6,3,3,cream);O(16,6,3,3,cream);B(5,8,13,2,paper);}
            Save(name);
        }
        static void Props()
        {
            Start(64,53);O(32,43,31,9,shadow);O(32,38,30,11,grey);O(32,35,30,11,stone);
            O(32,33,29,10,paper);O(32,33,26,8,blue);O(32,34,25,7,sea);
            for(int i=0;i<12;i++)B(12+R(38),32+R(5),3,1,cream);
            for(int i=0;i<5;i++){int x=10+i*11;B(x,40+(2-Math.Abs(i-2))*2,1,4,grey);}
            O(32,33,10,3,grey);B(27,18,11,15,stone);B(29,21,3,11,paper);
            O(32,19,15,5,grey);O(32,17,15,5,paper);O(32,17,12,3,sea);
            B(30,7,5,10,blue);B(31,5,2,12,cream);O(32,6,4,4,sea);O(31,5,2,2,cream);Save("fountain");
            Start(4,5);O(2,2,1,2,sea);B(1,1,1,2,cream);Save("drop");
            Start(13,10);O(4,6,4,3,0xf0debb);O(8,4,4,4,cream);Save("smoke");
            Start(10,7);O(2,3,2,3,red);O(7,3,2,3,sun);B(4,2,2,5,dark);Save("wings");
            Start(36,17);
            foreach(int x in new[]{4,29})B(x,1,3,16,dark);
            foreach(int y in new[]{2,6,11}){B(0,y,36,4,dark);B(1,y,34,2,light);B(1,y,34,1,sun);}
            Save("bench");
            Start(16,34);B(6,5,4,29,dark);B(7,13,1,17,light);B(4,30,8,4,dark);
            B(2,4,12,12,ink);B(4,6,8,8,sun);B(5,7,3,5,cream);B(8,5,1,10,wood);
            B(0,4,16,2,ink);B(3,2,10,2,pine);B(6,0,4,3,ink);Save("lamp");
            Start(16,17);B(0,7,16,3,dark);B(0,12,16,3,wood);B(0,7,16,1,light);B(1,2,4,15,dark);B(2,3,2,12,light);B(0,2,6,2,sun);Save("fence");
            Start(36,21);O(18,17,17,3,shadow);
            for(int i=0;i<23;i++){int x=3+R(30),y=5+R(10);O(x,y,3,3,pine);O(x,y-1,3,2,leaf);B(x-1,y-2,2,1,lime);}
            for(int i=0;i<12;i++){int x=2+R(31),y=4+R(10);O(x,y,2,2,i%2==0?cream:0xf58e83);B(x,y,1,1,sun);}
            Save("roses");
            Start(38,49);O(18,44,18,4,shadow);B(14,22,9,23,dark);B(17,32,4,12,wood);
            foreach(var p in new[]{(18,24),(11,19),(25,19),(19,12),(11,10),(23,9)})
            {
                O(p.Item1,p.Item2,11,9,pine);O(p.Item1,p.Item2-2,10,8,leaf);O(p.Item1,p.Item2-4,9,6,0x91b969);
                for(int j=0;j<6;j++)B(p.Item1-6+R(11),p.Item2-7+R(6),3,2,0xbacf79);
            }
            foreach(var p in new[]{(6,17),(20,23),(25,10),(29,18),(14,8)}){O(p.Item1,p.Item2,2,2,red);B(p.Item1-1,p.Item2-1,2,1,paper);}
            Save("apple");
            Start(16,22);
            for(int i=0;i<5;i++){int y=2+R(6),x=i*3+1;B(x,y,1,21-y,0xaf8137);O(x,y+2,1,4,0xe39533);B(x,y,1,5,0xffdf73);L(x,17,x+(i%2==0?3:-3),12,0xe6ac39);}
            Save("wheat");
            Start(90,56);O(45,29,44,26,shadow);O(45,27,41,24,stone);O(45,26,39,23,paper);O(45,26,38,21,blue);O(45,28,37,19,sea);
            for(int i=0;i<29;i++)B(17+R(54),14+R(24),2+R(4),1,0xace6d5);
            for(int i=0;i<7;i++){int x=18+R(53),y=19+R(18);O(x,y,4,2,leaf);O(x,y-1,3,1,lime);if(i%2==0)O(x,y-2,2,1,cream);}
            O(42,22,6,4,paper);O(46,17,3,4,cream);B(48,17,4,2,light);B(46,16,1,1,ink);Save("pond");
            Start(104,38);B(1,0,3,38,dark);B(100,0,3,38,dark);
            for(int i=0;i<100;i++)
            {
                int y=2+(int)(9*Math.Sin(Math.PI*i/100));
                B(i+2,y,1,2,dark);
                if(i%10<8)B(i+2,y+1,1,9-Math.Abs(i%10-4)*2,new[]{red,sun,sea,paper}[i/10%4]);
            }
            Save("flags");
            Start(24,22);B(10,4,4,18,dark);B(0,2,24,14,dark);B(2,4,20,10,light);
            B(4,5,8,8,cream);B(14,5,6,6,paper);B(6,6,4,1,dark);B(6,9,4,1,wood);B(16,7,2,2,red);
            B(1,0,22,3,wood);Save("board");
            Start(70,26);B(26,9,5,17,dark);B(39,9,5,17,dark);B(0,1,61,15,dark);B(1,2,59,1,sun);B(1,14,59,1,wood);
            for(int j=0;j<8;j++)B(60+j,1+j,1,15-2*j,dark);
            Label("HONEYWICK",31,5,cream);Save("sign");
        }
        // Pixel-grid paving. A shared mask avoids seams where lanes meet the square.
        static void Streets()
        {
            Start(576,464);
            for(int y=0;y<464;y++)for(int x=0;x<576;x++)
            {
                float u=14+x/16f, v=8-y/16f;
                bool Line(float a,float b,float end,float center,float w)=>a>=b&&a<=end&&Mathf.Abs(center-v)<w;
                bool Cross(float a,float min,float max,float w)=>v>=min&&v<=max&&Mathf.Abs(u-a)<w;
                float j=R(3)*.0625f;
                bool square=(u-32)*(u-32)+(v+6)*(v+6)<(5+j)*(5+j);
                bool lane=Line(u,14,18.8f,3,.85f+j)||Cross(18,-10.7f,3,.88f+j)||
                    Line(u,18,46,-2,.9f+j)||Line(u,18,49.7f,-10,.87f+j)||Cross(46,-10,1.6f,.73f+j)||
                    Cross(25,-12,1.4f,.74f+j)||Cross(32,-12,1.4f,.9f+j)||Cross(39,-12,1.4f,.7f+j)||
                    Cross(21,-10,-2,.64f+j)||Cross(43,-10,-2,.62f+j)||Cross(46,-12,-10,.62f+j)||
                    Line(u,18,46,-19.5f,.62f+j)||Cross(21.5f,-19.5f,-10,.61f+j)||
                    Cross(28.5f,-19.5f,-10,.61f+j)||Cross(35.5f,-19.5f,-10,.61f+j)||Cross(42.5f,-19.5f,-10,.61f+j);
                if(!lane&&!square)continue;
                int c=0xf2cc96;
                if(square)
                {
                    int row=y/6,col=(x+row%2*5)/11;
                    c=y%6==0||(x+row%2*5)%11==0?0xd3ac81:new[]{0xf6d3a2,0xeec696,0xf6c993,0xf9d6a4}[(col*7+row*13+col*row)%4];
                }
                else if(R(16)==0)c=0xe6b985;
                B(x,y,1,1,c);
            }
            Save("lanes");
        }
        static void Riverside()
        {
            Start(38,26);
            for(int i=0;i<14;i++)
            {
                int x=2+R(33),y=4+R(20);
                B(x,y,3,1,0xaabe60);B(x+1,y-2,1,2,0xd6df84);
                if(i%4==1){B(x,y-3,3,2,cream);B(x+1,y-3,1,1,sun);}
            }
            Save("meadow");
            Start(16,20);B(6,8,4,12,dark);B(7,8,1,12,light);B(1,3,14,10,ink);B(2,2,12,9,red);B(3,4,9,2,dark);B(2,7,11,1,0xff8e6d);
            B(11,0,1,9,ink);B(12,0,4,4,sun);Save("mailbox");
            Start(65,42);
            for(int i=0;i<9;i++)
            {
                B(i*7,7,7,30,dark);B(i*7,8,6,27,i%3==1?light:0xc5835f);
                for(int j=0;j<3;j++)B(i*7+1+R(4),10+R(16),1,3+R(5),wood);
                B(i*7+3,11,1,1,ink);B(i*7+3,31,1,1,ink);
            }
            foreach(int x in new[]{3,31,60})foreach(int y in new[]{4,33})
            {
                B(x-2,y,5,8,dark);B(x-1,y,1,7,light);O(x,y,3,2,ink);O(x,y,2,1,sun);
            }
            Save("pier");
            Start(55,43);
            O(26,34,24,6,0x70b3a3);
            for(int j=0;j<9;j++){B(1+j,26+j,53-2*j,1,ink);B(4+j,26+j,47-2*j,1,j<4?wood:dark);}
            B(2,26,50,2,light);B(26,0,2,27,dark);
            for(int j=1;j<23;j++)
            {
                B(29,j,(int)(j*.79f),1,j<11?red:cream);
                B(25-j*2/3,j,j*2/3,1,paper);
            }
            B(18,1,8,3,red);B(3,38,11,1,cream);B(40,39,12,1,cream);Save("boat");
            Start(48,24);
            for(int i=0;i<9;i++)
            {
                int x=3+R(40),y=4+R(16);O(x,y,3,1,leaf);O(x,y-1,2,1,lime);
                if(i%3==0){B(x-1,y-2,3,2,paper);B(x,y-3,1,2,red);}
            }
            Save("lilies");
            Start(56,28);
            B(25,10,4,18,dark);B(1,5,54,13,dark);B(2,5,52,1,light);
            for(int i=0;i<6;i++)B(26-i,i,2*i+1,1,dark);
            Label("HONEYWICK",28,8,cream);Save("north");
        }
        static void Art()
        {
            font=new Texture2D(2,2);font.LoadImage(System.IO.File.ReadAllBytes("Assets/StormRoofRun/Art/letters.png"));
            House("bakery","BAKERY",0xf99578,0xd85a55,0xab424c,paper);
            House("hall","HALL",0x93bdbe,0x4a8690,0x3c596a,paper,true);
            House("flowers","BLOOMS",0xf4afc0,0xc16b91,0x844965,0xffddab);
            House("inn","INN",0xffbf66,0xe58a45,0xb3573f,paper);
            House("post","POST",0x9dc7de,0x6487ae,0x475477,0xfbd6af);
            House("cottage","",0xb2cd85,0x71a166,0x4f7659,paper);
            House("hearth","",0xf79a71,0xcc6351,0x9e4348,0xffdda6);
            Mill();Stand("produce",red,true);Stand("breads",blue,false);
            Resident("baker",red,0xd59464,3);Resident("gardener",leaf,0xffedc8,1);Resident("miller",blue,0xe1a369,2);
            Resident("clerk",0x9964a2,0xa7bfbc,0);Resident("vendor",0xe8a14c,0xfaf0cb,0);
            Props();Streets();Riverside();Object.DestroyImmediate(font);
        }
        static GameObject Obj(string name,float x,float y,Transform parent=null)
        {
            var g=new GameObject(name);
            g.transform.SetParent(parent?parent:root,false);
            g.transform.position=new Vector3(x,y,0);
            return g;
        }
        // Raised scenery covers the player. Keep roofs above the trees behind them,
        // and attached details above their buildings. Ground art retains its own order.
        static int? WalkBehindOrder(string id) => id switch
        {
            "roses" => 5,
            "apple" => 6,
            "bakery" or "hall" or "flowers" or "cottage" or "inn" or "post" or "hearth" or "mill" => 7,
            "sails" or "smoke" or "produce" or "breads" or "fountain" or "bench" or "fence" => 8,
            "drop" or "flags" => 9,
            "lamp" => 11,
            "mailbox" or "board" or "sign" or "wings" => 10,
            _ => null
        };
        static SpriteRenderer Draw(string id,float x,float bottom,int order=4,float scale=1,Transform parent=null)
        {
            var s=Obj(id,x,bottom+sprites[id].rect.height*scale/32,parent).AddComponent<SpriteRenderer>();
            s.sprite=sprites[id];
            int? depth=WalkBehindOrder(id);
            s.sortingLayerName=depth.HasValue ? "walkBehind" : "foreground";
            s.sortingOrder=depth ?? order;
            s.transform.localScale=Vector3.one*scale;
            return s;
        }
        static BoxCollider2D Box(GameObject g,float width,float height,float y,bool trigger=false)
        {
            var box=g.AddComponent<BoxCollider2D>();
            box.size=new Vector2(width,height);box.offset=Vector2.up*y;box.isTrigger=trigger;
            return box;
        }
        static void Solid(string id,float x,float bottom,float width,float height,int order=5)
        {
            var s=Draw(id,x,bottom,order);
            Box(s.gameObject,width,height,bottom+height/2-s.transform.position.y);
        }
        static void Building(string id,float x,float y)
        {
            Solid(id,x,y,4.85f,3.45f);
            for(int i=0;i<3;i++)smoke.Add(Draw("smoke",x+1.65f,y+5.15f,7).transform);
        }
        static void Tree(float x,float y)=>Solid("apple",x,y,1.36f,1.4f,6);
        static void Roses(float x,float y)
        {
            Draw("roses",x,y,7,1,garden);
            if(bugs.Count<10)bugs.Add(Draw("wings",x,y+1,10).transform);
        }
        static void Fence(float x,float y,int n)
        {
            for(int i=0;i<n;i++)Draw("fence",x+i+.5f,y,6);
            Box(Obj("Fence posts",x+n*.5f,y),n,.48f,.4f);
        }
        static void Talk(GameObject go,string key,string name,string[] lines,Sprite face)
        {
            var npc=go.AddComponent<NPC>();
            npc.dialogueUI=template.dialogueUI;npc.dialogueText=template.dialogueText;
            npc.nameText=template.nameText;npc.npcPortrait=template.npcPortrait;npc.playerPortrait=template.playerPortrait;
            string file=Root+"Data/Dialogue/Honeywick/SO_"+ProjectAssetPaths.FileStem(key)+".asset";
            var text=AssetDatabase.LoadAssetAtPath<NpcDialogue>(file);
            if(!text){text=ScriptableObject.CreateInstance<NpcDialogue>();AssetDatabase.CreateAsset(text,file);}
            text.npcName=name;text.npcPortrait=face;text.typingSpeed=.025f;
            text.lines=lines.Select(s=>new NpcDialogue.Line{text=s}).ToArray();
            EditorUtility.SetDirty(text);npc.dialogue=text;
            Box(go,2.65f,2.35f,0,true);
        }
        static void Local(string id,string name,float x,float y,params string[] lines)
        {
            var go=Obj(name,x,y);
            var art=Draw(id,x,y-.47f,12,.86f,go.transform);
            residents.Add(art.transform);
            Box(go,.72f,.76f,0);
            Talk(go,id,name,lines,sprites[id]);
            VillageRoamerEditor.Configure(go,GameObject.FindWithTag("Player").transform);
        }
        static void Terrain()
        {
            Tilemap Map(string n)=>GameObject.Find(n).GetComponent<Tilemap>();
            ground=Map("background");water=Map("underground");soil=Map("soil");
            var foreground=Map("foreground");
            var waterTile=water.GetTile(Vector3Int.zero);
            for(int y=-29;y<=16;y++)for(int x=2;x<=60;x++)
            {
                var cell=new Vector3Int(x,y);
                if(!water.HasTile(cell))water.SetTile(cell,waterTile);
            }
            var grass=Enumerable.Range(0,23).Select(i=>AssetDatabase.LoadAssetAtPath<TileBase>(Root+"Art/Tilemaps/Tiles/Grass/Grass_"+i.ToString("D2")+".asset")).ToArray();
            for(int x=14;x<50;x++)for(int y=-21;y<8;y++)
            {
                int tile=(y==7?0:y==-21?20:10)+(x==14?0:x==49?2:1);
                ground.SetTile(new Vector3Int(x,y),grass[tile]);
            }
            // The western crossing stores the plank rotation on each cell, not in the tile asset.
            for(int x=8;x<=14;x++)for(int y=2;y<=3;y++)
            {
                var source=new Vector3Int(x==8?-14:x==14?-9:-12,y-5);
                var destination=new Vector3Int(x,y);
                foreground.SetTile(destination,foreground.GetTile(source));
                foreground.SetTransformMatrix(destination,foreground.GetTransformMatrix(source));
            }
            var edge=ground.GetComponent<EdgeCollider2D>();
            var pts=edge.points.ToList();
            Vector2 LocalPoint(float x,float y)=>(Vector2)edge.transform.InverseTransformPoint(new Vector3(x,y))-edge.offset;
            if(pts.Count==43)pts.RemoveRange(28,12);
            if(pts.Count==39)pts.RemoveRange(28,8);
            if(pts.Count==31)
            {
                pts.InsertRange(28,new[]{LocalPoint(8.7f,2),LocalPoint(14,2),LocalPoint(14,-20.5f),
                    LocalPoint(49.5f,-20.5f),LocalPoint(49.5f,-10.86f),
                    LocalPoint(53.12f,-10.86f),LocalPoint(53.12f,-9.14f),LocalPoint(49.5f,-9.14f),
                    LocalPoint(49.5f,7.95f),LocalPoint(14,7.95f),
                    LocalPoint(14,4),LocalPoint(8.7f,4)});
                edge.points=pts.ToArray();
                EditorUtility.SetDirty(edge);
            }
            else throw new Exception("Review changed shoreline before placing bridge");
            // Reuse the same soil and crop maps for planting, harvesting, and save restoration.
            var dirt=soil.GetTilesBlock(soil.cellBounds).First(t=>t);
            for(int x=15;x<=16;x++)for(int y=-8;y<=-6;y++)soil.SetTile(new Vector3Int(x,y),dirt);
            foreach(var t in new[]{ground,water,foreground,soil})EditorUtility.SetDirty(t);
            Draw("lanes",32,-21,1);
            var west=Object.FindAnyObjectByType<WestVillageCamera>();
            var bounds=Obj("Honeywick bounds",0,0).AddComponent<PolygonCollider2D>();
            bounds.isTrigger=true;
            bounds.points=new[]{new Vector2(0,-22),new Vector2(58,-22),new Vector2(58,9),new Vector2(0,9)};
            west.honeywick=bounds;EditorUtility.SetDirty(west);
        }
        static void Town()
        {
            Draw("sign",6.6f,3.45f,10,.8f);
            Draw("north",-3.3f,-3.68f,11,.62f);
            Draw("pier",51.25f,-11.35f,5);
            Draw("boat",51.75f,-14.2f,4);
            Draw("mailbox",33.65f,-18.94f,10);
            Draw("mailbox",47.8f,.02f,10);
            foreach(var (x,y) in new (float,float)[]{(13,-5),(12,-18),(26,-22),(43,-22),(51,-3),(52,4),(47,8.5f),(41,9.2f),(19,8.8f),(50.9f,-17)})
                Draw("lilies",x,y,1);
            foreach(var (x,y) in new (float,float)[]{(15.5f,1.1f),(19.8f,2.45f),(21.35f,4.35f),(15.45f,-3.42f),
                (19.77f,-3.8f),(26.9f,-3.55f),(37.1f,-4.25f),(43.55f,-1.47f),(48.44f,-3.14f),
                (14.97f,-12.7f),(14.98f,-16.3f),(16.3f,-19.7f),(20.1f,-12.8f),(23f,-11.94f),
                (27.28f,-8.98f),(30.3f,-12.78f),(33.92f,-9.46f),(37f,-8.95f),(44.5f,-12.95f),
                (48.12f,-12.46f),(48.26f,-18.93f),(20.45f,-18.8f),(48.47f,-.58f),(35.5f,2.9f)})
                Draw("meadow",x,y,2);

            Draw("flags",11.35f,3.84f,9,1);
            Draw("flags",17.7f,4.1f,8);
            Draw("flags",32,-1.52f,8);
            foreach(float x in new[]{8.4f,14.35f})
            {
                Draw("lamp",x,1.22f,8,.76f);
                Draw("lamp",x,3.87f,8,.76f);
            }
            Building("bakery",25,.5f);Building("hall",32,.5f);Building("flowers",39,.5f);Building("cottage",46,.5f);
            Building("inn",25,-18.56f);Building("post",32,-18.56f);Building("hearth",39,-18.56f);Building("cottage",46,-18.56f);
            Solid("mill",18,-18.56f,3.25f,3.55f);
            life.sails=Draw("sails",18,-16.94f,8).transform;
            Solid("produce",24.5f,-6.5f,3.52f,2.08f);
            Solid("breads",39.5f,-6.5f,3.52f,2.08f);
            Solid("fountain",32,-7.3f,3.55f,1.62f,7);
            for(int i=0;i<8;i++)spray.Add(Draw("drop",32,-4.84f,9).transform);
            Solid("pond",46.4f,-8.2f,4.92f,2.96f);
            foreach(float x in new[]{28.4f,35.6f})
            {
                Solid("bench",x,-6.55f,2.18f,.7f);
                Solid("lamp",x,-5.15f,.48f,.48f,7);
                Roses(x,-8.65f);
            }
            foreach(float x in new[]{21.8f,28.45f,35.55f,42.4f})
            {
                Solid("lamp",x,-.85f,.48f,.48f,7);
                Solid("lamp",x-.12f,-11.89f,.48f,.48f,7);
                Roses(x,.55f);Roses(x+1,-17.35f);
                Tree(x+1.87f,-14.44f);
            }
            foreach(float x in new[]{15.65f,18.25f,20.85f,28.6f,35.5f,42.5f})Tree(x,4.85f);
            Tree(15.55f,-1.45f);Tree(20.25f,-.65f);
            Tree(44.65f,-4.7f);Tree(48,-4.66f);
            Roses(15.5f,.7f);Roses(20.5f,3.45f);Roses(48.3f,-.9f);
            Fence(14.5f,-4.85f,3);Fence(18.9f,-4.85f,2);
            Fence(14.5f,-9.12f,3);Fence(18.9f,-9.12f,2);
            Fence(22,-8.96f,2);Fence(40,-8.96f,2);
            Fence(43.9f,-8.96f,5);
            for(int i=0;i<3;i++)for(int j=0;j<4;j++)
                Draw("wheat",19.2f+i*.62f,-5.7f-j*.785f,4+j,.82f);
            Local("miller","Oat",19.4f,-10.15f,"Seeds go in the dark soil by the mill.","Stand on a plot and press E to plant.");
            Local("baker","Bram",37.75f,-7.44f,"I saved a warm roll for the postie.","Sell spare ingredients at my counter by the clock tower.");
            Local("clerk","Pip",33.7f,-11.22f,"Letters for the whole island!","The bridge home is northwest of here.");
            Local("gardener","Fern",40.35f,-.15f,"These roses love the sea breeze.","The pond is just past the bread stall.");
            Local("vendor","Clover",23.55f,-7.46f,"A bag of sugar costs five coins.","Need coins? Sell spare ingredients at the bakery by the clock tower.");
            var berth=Obj("Ferry timetable",52.4f,-10);
            Talk(berth,"berth","Ferry board",new[]{"The ferry waits for calmer water.","Market day is every day in Honeywick."},sprites["boat"]);
            var sign=Obj("Village directory",30.5f,-2.35f);
            Draw("board",30.5f,-2.73f,8,1,sign.transform);
            Box(sign,1,.5f,0);
            Talk(sign,"directory","Honeywick",new[]{"North: bakery, hall and flowers.","South: post, inn and windmill.","West: farm bridge and home."},sprites["hall"]);
            foreach(bool bakery in new[]{false,true})
            {
                var counter=Obj(bakery?"Bakery counter":"Farm counter",bakery?40.35f:25.35f,-6.6f);
                var market=counter.AddComponent<MarketCounter>();
                market.bakery=bakery;market.panel=Object.FindAnyObjectByType<MilkMoon.CowInteractable>().panel;
                Box(counter,1.65f,1.95f,0,true);
            }
            var storm=Object.FindAnyObjectByType<StormRoofRun.StormVillageDirector>();
            storm.transform.position=new Vector3(34.55f,-7.55f,0);storm.village=life;
            EditorUtility.SetDirty(storm);
            life.player=GameObject.FindWithTag("Player").transform;
            life.residents=residents.ToArray();life.smoke=smoke.ToArray();life.spray=spray.ToArray();life.butterflies=bugs.ToArray();
        }
        public static string Main()
        {
            var scene=SceneManager.GetActiveScene();
            if(scene.name!="EnterLobby"||scene.isDirty||Application.isPlaying)throw new Exception("Open saved EnterLobby");
            Art();
            template=GameObject.Find("chicken").GetComponent<NPC>();
            var prior=Object.FindAnyObjectByType<HoneywickLife>();
            if(prior)Object.DestroyImmediate(prior.gameObject);
            root=new GameObject("Honeywick").transform;
            garden=Obj("Wind garden",0,0).transform;
            life=root.gameObject.AddComponent<HoneywickLife>();
            Terrain();Town();
            // Preserve the farm camera's authored position when Cinemachine previews in edit mode.
            var cam=Camera.main;
            if(cam)cam.transform.position=new Vector3(-3.8131626f,-1.63235f,-10);
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new Exception("Could not save village");
            AssetDatabase.SaveAssets();
            return $"{sprites.Count} sprites, {root.childCount} objects, {residents.Count} residents";
        }
    }
}
