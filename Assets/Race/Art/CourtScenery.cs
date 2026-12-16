using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Starfall
{
    internal static class CourtScenery
    {
        internal const float Parapet=1.12f;

        // Size is the longest imported dimension. Turn each side piece in
        // towards the court while keeping its footprint on a 2 x 4 ledge.
        readonly struct Piece
        {
            public readonly int id;
            public readonly float size,turn;
            public Piece(int id,float size,float turn=0)
            {
                this.id=id;
                this.size=size;
                this.turn=turn;
            }
        }

        static readonly Piece
            Shaft=new(21,3.2f,14), Drum=new(22,1.78f,4), FallenColumn=new(23,3.1f,90),
            Swans=new(24,1.68f,8), Tripod=new(25,2.22f,12),
            Priestess=new(26,3.55f,14), Lion=new(27,1.85f,8), Owl=new(28,1.85f,12),
            King=new(29,1.7f,7), Wing=new(30,2.4f,10), Horse=new(31,1.74f,6),
            SunArch=new(32,4.48f), GardenArch=new(33,4.12f),
            Amphora=new(34,2.24f,18), Krater=new(35,1.68f,8),
            Ivy=new(36,1.7f,7), Aloe=new(37,2.78f,85),
            Olive=new(38,3.32f), Windswept=new(39,3.75f),
            Tidal=new(40,2.2f,14), Amethyst=new(41,1.68f,12), Ember=new(42,1.6f,11),
            Coping=new(43,3.94f,90), Capital=new(44,1.83f);

        static (Piece left,Piece right,Piece north) Furnishings(string design) => design switch
        {
            "atrium" or "quay" => (Ivy,Owl,Windswept),
            "dial" or "meridian" => (Priestess,Tripod,SunArch),
            "altar" or "lens" => (Amphora,Amethyst,GardenArch),
            "gauntlet" or "narrows" => (Ember,Lion,default),
            "spire" or "sanctum" => (Priestess,Krater,SunArch),
            "canopy" => (Shaft,Aloe,Olive),
            "cistern" => (Tidal,FallenColumn,default),
            "rampart" => (Coping,Drum,GardenArch),
            "sundial" => (Swans,Capital,default),
            "orrery" => (Wing,Amphora,SunArch),
            "barbican" or "sentry" => (Lion,Horse,default),
            "eclipse" => (King,Amethyst,default),
            "gallery" => (Wing,King,SunArch),
            "font" => (Aloe,Tidal,Windswept),
            "grove" => (Ivy,Aloe,Olive),
            "vault" => (Krater,Owl,SunArch),
            "obelisks" => (Shaft,Ember,default),
            _ => (Wing,FallenColumn,GardenArch)
        };

        internal static HashSet<Vector2Int> Dress(Transform parent,Map map,int index,
            bool[] gates,Stonework trim,bool light)
        {
            var room=map.rooms[index];
            var (left,right,north)=Furnishings(room.id);
            var reserved=new HashSet<Vector2Int>();
            int sign=((map.seed^index)&1)==0 ? 1 : -1;

            void Place(Piece piece,Vector3 at,float yaw)
            {
                var model=Expansion.Place(piece.id,parent,at,yaw,piece.size);
                if (piece.id==24 || piece.id==25)
                    Look.Glow(model,Vector3.up*(piece.id==24 ? .68f : .92f),"FFA04C",1.18f,true);
                if (light)
                    foreach (var mesh in model.GetComponentsInChildren<MeshRenderer>())
                        mesh.shadowCastingMode=ShadowCastingMode.Off;
            }

            // Keep the three-cell openings, their braziers and both faces of
            // the gate galleries free. A gate moves its piece to the other wall.
            void Side(Piece piece,int side,int end)
            {
                if (gates[side<0 ? 0 : 2]) side=-side;
                reserved.Add(new Vector2Int(6*side,3*end));
                reserved.Add(new Vector2Int(6*side,4*end));
                Place(piece,new Vector3(12*side,Parapet-.035f,7*end),180+side*piece.turn);
            }
            Side(left,-sign,1);
            Side(right,sign,index==0 ? 1 : -1);

            // The camera looks north. Tall silhouettes belong against the
            // valley, never in front of another room, even across a sealed seam.
            if (north.id==0) return reserved;
            foreach (var other in map.rooms)
                if (other.x==room.x && other.y==room.y+1) return reserved;

            for (int x=2;x<=4;x++) reserved.Add(new Vector2Int(sign*x,6));
            var ledge=new Vector3(6*sign,Parapet,12);
            if (north.id==Olive.id || north.id==Windswept.id)
            {
                // A shallow projecting bed carries the exposed roots.
                ledge+=new Vector3(0,.18f,.41f);
                trim.Block(ledge,4.18f,2.76f,.21f,"C4A580",.056f);
                trim.Block(ledge-Vector3.up*.076f,4.21f,2.79f,.034f,"CE9957",.01f);
                ledge-=Vector3.up*.07f;
            }
            Place(north,ledge-Vector3.up*.025f,180);
            return reserved;
        }
    }
}
