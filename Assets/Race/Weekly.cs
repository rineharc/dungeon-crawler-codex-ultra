using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Starfall
{
    // Credentials are scoped to one configured authority. Only an explicit
    // weekly action connects. The API never receives an offline replay.
    public sealed class Weekly
    {
        [Serializable] class Guest { public string name; }
        [Serializable] class Identity { public string name, id, token; }
        [Serializable] class Start { public string week, hash, rulesVersion; }
        [Serializable] class Proof { public int elapsedMs; public Split[] events; }
        [Serializable] class Problem { public string error; }
        [Serializable] public class Row { public int rank, bestMs; public string name; }
        [Serializable] public class Board { public Row[] entries; public Row personal; public int total; }
        [Serializable] public class Receipt { public bool accepted; public int bestMs, rank; }

        public const int PageSize = 6;
        readonly string url, key;
        readonly Catalog catalog;
        string token;
        public string name, week, hash, error, attempt;
        public int page;
        public Map map;
        public Board board;
        public Receipt receipt;

        public Weekly(Catalog c, string endpoint)
        {
            catalog = c;
            url = endpoint.TrimEnd('/');
            key = "weekly." + Dungeon.Hash(url) + ".";
            token = PlayerPrefs.GetString(key+"credential","");
            name = PlayerPrefs.GetString(key+"name","Wayfarer");
        }

        IEnumerator Send(string verb,string path,object body,bool auth, Action<UnityWebRequest> read)
        {
            error = null;
            if (!Uri.TryCreate(url,UriKind.Absolute,out var uri) ||
                !(uri.Scheme=="https" || (uri.Scheme=="http" && uri.IsLoopback)))
            {
                error = "Set an HTTPS server or a local loopback URL.";
                yield break;
            }
            using var r = new UnityWebRequest(url+"/v1/"+path,verb);
            r.downloadHandler = new DownloadHandlerBuffer();
            if (body!=null)
            {
                r.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(body)));
                r.SetRequestHeader("Content-Type","application/json");
            }
            if (auth && token.Length>0) r.SetRequestHeader("Authorization","Bearer "+token);
            r.timeout = 9;
            r.redirectLimit = 0;
            yield return r.SendWebRequest();
            if (r.result!=UnityWebRequest.Result.Success)
            {
                error = "Weekly service unavailable. Offline runs still work.";
                // The week can roll over while a player is choosing a hero.
                // Show the download action instead of retrying a stale map.
                if (r.responseCode==409 && path=="attempts") map=null;
                if (r.responseCode==401)
                {
                    token="";
                    PlayerPrefs.DeleteKey(key+"credential");
                    PlayerPrefs.Save();
                }
                try
                {
                    var p = JsonUtility.FromJson<Problem>(r.downloadHandler.text);
                    if (!string.IsNullOrEmpty(p?.error)) error=p.error;
                }
                catch (Exception) { /* A proxy may have returned plain text. */ }
                yield break;
            }
            try { read(r); }
            catch (Exception) { error = "Incompatible challenge. Please update Starfall."; }
        }

        public IEnumerator Load()
        {
            map=null;
            board=null;
            yield return Send("GET","weekly",null,false,r=>
            {
                string json = new UTF8Encoding(false,true).GetString(r.downloadHandler.data);
                string expected = r.GetResponseHeader("X-Map-Hash");
                if (expected!=Dungeon.Hash(json))
                {
                    error="Map verification failed. Download again.";
                    return;
                }
                Map m = JsonUtility.FromJson<Map>(json);
                Dungeon.Validate(catalog,m);
                week=r.GetResponseHeader("X-Week");
                if (string.IsNullOrEmpty(week)) throw new FormatException();
                hash=expected;
                map=m;
            });
        }

        public IEnumerator SaveName(string display)
        {
            bool create = token.Length==0;
            yield return Send(create?"POST":"PATCH",create?"guests":"me",new Guest{name=display},!create,r=>
            {
                var me=JsonUtility.FromJson<Identity>(r.downloadHandler.text);
                if (create && string.IsNullOrEmpty(me.token)) throw new FormatException();
                if (create) token=me.token;
                name=me.name;
                PlayerPrefs.SetString(key+"credential",token);
                PlayerPrefs.SetString(key+"name",name);
                PlayerPrefs.Save();
            });
        }

        public IEnumerator Begin()
        {
            attempt = null;
            receipt = null;
            if (token.Length==0)
            {
                yield return SaveName(name);
                if (error!=null) yield break;
            }
            yield return Send("POST","attempts",new Start{week=week,hash=hash,rulesVersion=map.rules},true,
                r=> {
                    var id=JsonUtility.FromJson<Identity>(r.downloadHandler.text).id;
                    if (!Guid.TryParse(id,out _)) throw new FormatException();
                    attempt=id;
                });
        }

        public IEnumerator Finish(Trial trial)
        {
            var body=new Proof{elapsedMs=trial.ms,events=trial.events.ToArray()};
            yield return Send("POST","attempts/"+attempt+"/finish",body,true,r=>
            {
                var result=JsonUtility.FromJson<Receipt>(r.downloadHandler.text);
                if (!result.accepted) throw new FormatException();
                receipt=result;
            });
        }

        public IEnumerator Scores(int index)
        {
            yield return Send("GET",$"leaderboard?week={UnityWebRequest.EscapeURL(week)}&offset={index*PageSize}&limit={PageSize}",null,true,r=>
            {
                var result=JsonUtility.FromJson<Board>(r.downloadHandler.text);
                if (result.entries==null) throw new FormatException();
                page=index;
                board=result;
            });
        }
    }
}
