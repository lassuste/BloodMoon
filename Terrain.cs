using System;
using System.Collections.Generic;

// Each cell is one character on the wire. The server owns the grid and all mutations.
static class Tile {
    public const char Refuge='U',Shrine='L',Altar='A',Chest='K';
    public const char Floor='.',Wall='#',Tree='T',Rock='R',Fragile='F',Water='~',Bush='b',
        Barrel='B',Grave='g',Mushroom='m',Trap='x',Crystal='C',Portal='O',Bog='p';
    public static bool Solid(char k){
        return k==Wall||k==Tree||k==Rock||k==Fragile;
    }
}

class Terrain {
    public const int Width=50,Size=80,Edge=Width*Size/2,Count=Width*Width;
    public readonly char[] cells=new char[Count];
    public readonly int[] regions={0,1,2,3};
    public readonly int[] portals=new int[4];
    public readonly bool[] frozen=new bool[Count];
    public string layout;
    // Prefabs are rotated independently. A clear border around every fragment links the paths.
    static readonly string[][] blocks={
        new[]{"..T..","Tb.T.","...bT",".T...",".b.Tb"},
        new[]{"Tb..T","..R..","b...b","T.T..","..bT."},
        new[]{"g.R.g",".....","R.g.R",".....","g...g"},
        new[]{"..g..","R...R",".g.g.","..R..","g...g"},
        new[]{"..p.m",".~~..","..~p.","mp..R","..R.."},
        new[]{"m.p.R",".p...","..~~.","R..~.","..m.p"},
        new[]{"##F#.","....B",".C...","x.###","....."},
        new[]{"#..#.","#..F.","F.C#.","...#.","B...x"}
    };
    public static int Cell(double x,double y){
        int i=(int)((x+Edge)/Size),j=(int)((y+Edge)/Size);
        return (i<0?0:i>=Width?Width-1:i)+(j<0?0:j>=Width?Width-1:j)*Width;
    }
    public static int X(int cell){return cell%Width*Size-Edge+Size/2;}
    public static int Y(int cell){return cell/Width*Size-Edge+Size/2;}
    public static int Region(double x,double y){return (x>0?1:0)+(y>0?2:0);}
    static int Local(int q,int i,int j){
        return (q%2==0?24-i:25+i)+(q<2?24-j:25+j)*Width;
    }
    static bool Reserved(int c){
        int x=Math.Abs(X(c)),y=Math.Abs(Y(c));
        return x*x+y*y<380*380||(x-1190)*(x-1190)+(y-1190)*(y-1190)<260*260;
    }
    readonly int limit;
    // The crypt uses the same collision and routing grid with a single central pillar.
    public static Terrain Crypt(){
        var room=new Terrain();
        for(int i=0;i<Count;i++){
            int x=Math.Abs(X(i)),y=Math.Abs(Y(i));
            room.cells[i]=x>=room.limit||y>=room.limit||(x<Size&&y<Size)?Tile.Wall:Tile.Floor;
        }
        room.layout=new string(room.cells);
        return room;
    }
    Terrain(){limit=Balance.CryptEdge;for(int i=0;i<4;i++)regions[i]=3;}
    public Terrain(int seed,int limit=Edge){
        this.limit=limit;
        var rng=new Random(seed);
        for(int q=3;q>0;q--){
            int j=rng.Next(q+1),t=regions[j];regions[j]=regions[q];regions[q]=t;
        }
        for(int attempt=0;attempt<12;attempt++){
            for(int i=0;i<Count;i++)cells[i]=Tile.Floor;
            for(int q=0;q<4;q++){
                int region=regions[q];
                for(int u=2;u<=16;u+=7)for(int v=2;v<=16;v+=7){
                    string[] block=blocks[region*2+rng.Next(2)];
                    int turn=rng.Next(4);
                    for(int i=0;i<5;i++)for(int j=0;j<5;j++){
                        int a=i,b=j;
                        for(int k=0;k<turn;k++){int tmp=a;a=b;b=4-tmp;}
                        int c=Local(q,u+a,v+b);
                        if(!Reserved(c))cells[c]=block[j][i];
                    }
                    int at=Local(q,u+rng.Next(5),v+rng.Next(5));
                    if(!Reserved(at)&&cells[at]==Tile.Floor)cells[at]="RbBxmC"[rng.Next(6)];
                }
                // Give each of the eight starting directions a cache outside the shrine.
                cells[Local(q,q==1||q==2?3:0,q==1||q==2?0:3)]=Tile.Crystal;
                cells[Local(q,2,2)]=Tile.Crystal;
                portals[q]=Local(q,7,5+rng.Next(3));
                cells[portals[q]]=Tile.Portal;
            }
            // Keep a dry perimeter and exclude unused cells from pathfinding.
            if(limit<Edge)for(int c=0;c<Count;c++){
                int distance=Math.Max(Math.Abs(X(c)),Math.Abs(Y(c)));
                if(distance>limit)cells[c]=Tile.Wall;
                else if(distance>limit-Size)cells[c]=Tile.Floor;
            }
            if(Connected()){layout=new string(cells);return;}
        }
        // Open any isolated pockets even if a future prefab closes an entire passage.
        for(int i=0;i<Count;i++)if(Blocked(i)&&Math.Max(Math.Abs(X(i)),Math.Abs(Y(i)))<limit)cells[i]=Tile.Floor;
        layout=new string(cells);
    }
    public bool Blocked(int c){
        return Tile.Solid(cells[c])||cells[c]==Tile.Water&&!frozen[c];
    }
    public bool Fits(double x,double y,int radius,bool dry=false){
        if(Math.Abs(x)>limit-radius||Math.Abs(y)>limit-radius)return false;
        int a=Cell(x-radius,y-radius),b=Cell(x+radius,y+radius);
        for(int j=a/Width;j<=b/Width;j++)for(int i=a%Width;i<=b%Width;i++){
            int c=j*Width+i;
            if(Blocked(c)||dry&&cells[c]==Tile.Water)return false;
        }
        return true;
    }
    // Return a reachable dry point for loot, summons and thawing tiles.
    public void Place(Body b,int radius){
        if(Fits(b.x,b.y,radius,true))return;
        int c=Cell(b.x,b.y),best=Cell(0,0);
        double dist=double.MaxValue;
        for(int r=1;r<Width;r++){
            for(int j=Math.Max(0,c/Width-r);j<=Math.Min(Width-1,c/Width+r);j++)
            for(int i=Math.Max(0,c%Width-r);i<=Math.Min(Width-1,c%Width+r);i++){
                int n=j*Width+i;
                if(Blocked(n)||cells[n]==Tile.Water)continue;
                double dx=X(n)-b.x,dy=Y(n)-b.y;
                if(dx*dx+dy*dy<dist){best=n;dist=dx*dx+dy*dy;}
            }
            if(dist<double.MaxValue)break;
        }
        b.x=X(best);b.y=Y(best);
    }
    // Swept motion, with axis sliding. A dash never jumps over a tile.
    public void Slide(Body b,double dx,double dy,int radius,bool ram=false){
        int steps=Math.Max(1,(int)Math.Ceiling(Math.Max(Math.Abs(dx),Math.Abs(dy))/10));
        dx/=steps;dy/=steps;
        for(int i=0;i<steps;i++){
            if(ram)BreakWall(b.x+dx,b.y+dy,radius);
            if(Fits(b.x+dx,b.y,radius))b.x+=dx;
            if(Fits(b.x,b.y+dy,radius))b.y+=dy;
        }
    }
    public Action<int> ramImpact;
    void BreakWall(double x,double y,int r){
        for(int u=-r;u<=r;u+=2*r)for(int v=-r;v<=r;v+=2*r){
            int c=Cell(x+u,y+v);
            if(cells[c]==Tile.Fragile&&ramImpact!=null)ramImpact(c);
        }
    }
    public void Put(int cell,char type){
        if(cells[cell]!=Tile.Floor)throw new InvalidOperationException("Site must be on open ground");
        cells[cell]=type;layout=new string(cells);
    }
    public void Remove(int cell){
        bool solid=Blocked(cell);
        cells[cell]=Tile.Floor;
        layout=new string(cells);
        if(solid)routes.Clear();
    }
    public void Freeze(int cell,bool ice){
        frozen[cell]=ice;
        routes.Clear();
    }
    // Flood fill also serves as a reverse shortest-path field for all pursuers of a target.
    readonly Dictionary<int,int[]> routes=new Dictionary<int,int[]>();
    readonly int[] queue=new int[Count];
    static readonly int[] directions={1,-1,Width,-Width};
    int[] Field(int goal){
        int[] next;
        if(routes.TryGetValue(goal,out next))return next;
        if(routes.Count>=24)routes.Clear();
        next=new int[Count];
        int head=0,tail=0;
        queue[tail++]=goal;next[goal]=goal+1;
        while(head<tail){
            int c=queue[head++];
            foreach(int delta in directions){
                int n=c+delta;
                if(n<0||n>=Count||next[n]!=0||Math.Abs(n%Width-c%Width)>1||Blocked(n))continue;
                next[n]=c+1;queue[tail++]=n;
            }
        }
        return routes[goal]=next;
    }
    public bool Reachable(int from,int to){
        return !Blocked(to)&&Field(to)[from]!=0;
    }
    public bool Connected(){
        routes.Clear();
        var field=Field(Cell(0,0));
        for(int i=0;i<Count;i++)if(!Blocked(i)&&field[i]==0)return false;
        return true;
    }
    // Sweep the body across each column, checking the rows touched between entry and exit.
    public bool Clear(Body a,Body b,int radius,int ignore=-1){
        if(a.x>b.x){Body temp=a;a=b;b=temp;}
        double dx=b.x-a.x,dy=b.y-a.y;
        int left=Cell(a.x-radius,a.y)%Width,right=Cell(b.x+radius,b.y)%Width;
        for(int i=left;i<=right;i++){
            double x=i*Size-Edge;
            double enter=dx==0?0:Math.Max(0,(x-radius-a.x)/dx);
            double exit=dx==0?1:Math.Min(1,(x+Size+radius-a.x)/dx);
            double y0=a.y+enter*dy,y1=a.y+exit*dy;
            int first=Cell(0,Math.Min(y0,y1)-radius)/Width,last=Cell(0,Math.Max(y0,y1)+radius)/Width;
            for(int j=first;j<=last;j++){
                int c=j*Width+i;
                if(c!=ignore&&(radius==0?Tile.Solid(cells[c]):Blocked(c)))return false;
            }
        }
        return true;
    }
    public double Route(Body a,Body b,int radius,double direct){
        int start=Cell(a.x,a.y),goal=Cell(b.x,b.y);
        if(start==goal||Clear(a,b,radius))return direct;
        int n=Field(goal)[start]-1;
        if(n<0)return direct;
        // Center before taking a right-angle turn to avoid catching a corner.
        double x=X(n),y=Y(n);
        if(X(start)==x&&Math.Abs(a.x-x)>Size/2-radius-1)y=Y(start);
        if(Y(start)==y&&Math.Abs(a.y-y)>Size/2-radius-1)x=X(start);
        return Math.Atan2(y-a.y,x-a.x);
    }
}
