using System;
using System.Collections;
using UnityEngine;

namespace MinoIsland
{
    /// <summary>Scene controller. Gameplay changes are saved before their decorative animation starts.</summary>
    public sealed partial class MinoGame : MonoBehaviour
    {
        [SerializeField] Shader standardShader = null; // Direct scene reference keeps the built-in shader in mobile builds.
        Camera view;
        CoveArt art;
        IslandState game;
        IslandSound fx;
        Transform mino, hut, branch;
        readonly Transform[] pieces = new Transform[4], previews = new Transform[2];
        readonly Vector3[] slots =
        {
            new Vector3(-6.35f,.08f,-2.8f), new Vector3(-3.12f,.08f,-4.1f),
            new Vector3(.08f,.08f,-2.55f), new Vector3(3.35f,.08f,-3.95f)
        };
        readonly Vector3[] sites =
        {
            new Vector3(-5.5f,0,-2.85f), new Vector3(-1.35f,0,-3.2f), new Vector3(2.85f,0,-2.8f)
        };
        static readonly Vector3 Rock = new Vector3(-1,.35f,4.65f), Shore = new Vector3(-1,0,.08f),
            Drift = new Vector3(3,-.13f,3.7f), Gap = new Vector3(6,.12f,.5f),
            Dock = new Vector3(4.92f,.11f,-4.7f), Flowers = new Vector3(6.25f,.18f,3.7f);
        bool busy, changingRoof, inGarden;
        int selected = -1, held = -1;
        Vector2 down, cursor;
        bool dragging;
        float idle;
        Vector3 Door => sites[game.site] + new Vector3(0,0,-1.63f);
        bool RoofMode => changingRoof || game.step == Step.Roof;
        Panel panel;
        enum Panel { None, Album, Settings, Reset }

        void Awake()
        {
            Application.targetFrameRate = 60;
            game = IslandSave.Load();
            view = new GameObject("Koy kamerası", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            view.tag = "MainCamera";
            view.transform.position = new Vector3(0,25,-34);
            view.transform.LookAt(Vector3.zero);
            view.orthographic = true;
            view.nearClipPlane = .1f;
            view.farClipPlane = 130f;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(.22f,.8f,.83f);
            if (standardShader == null && Shader.Find("Standard") == null)
                Debug.LogError("Standard shader bulunamadı. Yerleşik render hattı gereklidir.");
            SizeView();
            art = gameObject.AddComponent<CoveArt>();
            art.Build();
            mino = art.CreateOtter();
            fx = gameObject.AddComponent<IslandSound>();
            fx.Muted = game.muted;
            Rebuild();
        }

        void SizeView()
        {
            view.orthographicSize = Mathf.Max(6.95f, 10.95f / Mathf.Max(.25f,view.aspect));
        }

        static void Remove(ref Transform t)
        {
            if (t != null) Destroy(t.gameObject);
            t = null;
        }

        void Rebuild()
        {
            ClearGesture();
            selected = -1;
            idle = 0;
            for (int i = 0; i < pieces.Length; i++)
            {
                Remove(ref pieces[i]);
                if (game.pieces[i] < 0) continue;
                pieces[i] = art.CreateItem(game.pieces[i]);
                pieces[i].position = slots[i];
                pieces[i].rotation = Quaternion.Euler(0,i%2 == 0 ? -13 : 14,0);
            }
            Remove(ref branch);
            Remove(ref hut);
            for (int i = 0; i < 2; i++)
            {
                Remove(ref previews[i]);
                if (!RoofMode) continue;
                previews[i] = art.CreateItem(3+i);
                previews[i].position = new Vector3(-4.5f + i*6.1f,.03f,-3.18f);
            }
            if (game.HasHome && !RoofMode)
            {
                hut = art.CreateItem(3+game.roof);
                hut.position = sites[game.site];
            }
            if (game.step == Step.Fetch || game.step == Step.Repair)
            {
                branch = art.CreateItem(0);
                branch.position = game.step == Step.Fetch ? Drift : Dock;
                branch.gameObject.SetActive(!RoofMode);
            }
            art.SetGarden(game.step == Step.Garden);
            mino.position = RestPoint();
            mino.rotation = Quaternion.identity;
        }

        Vector3 RestPoint()
        {
            if (game.step == Step.Merge || game.step == Step.Launch) return Rock;
            if (RoofMode || !game.HasHome) return Shore;
            if (game.step == Step.Repair) return Dock + new Vector3(.1f,-.1f,1.1f);
            return inGarden ? Flowers : Door;
        }

        void OnApplicationFocus(bool focus) { if (!focus) ClearGesture(); }
        void OnApplicationPause(bool pause) { if (pause) ClearGesture(); }
        void ClearGesture() { held = -1; dragging = false; downHit = Hit.None; }

        // Screen-based hit testing makes narrow branches and the otter equally easy to target.
        Vector2 Pixel(Vector3 world)
        {
            Vector3 p = view.WorldToScreenPoint(world);
            return new Vector2(p.x,Screen.height-p.y);
        }
        Vector3 DragPoint()
        {
            var ray = view.ScreenPointToRay(new Vector3(cursor.x,Screen.height-cursor.y,0));
            var plane = new Plane(Vector3.up,new Vector3(0,.65f,0));
            plane.Raycast(ray,out float distance);
            return ray.GetPoint(distance);
        }

        void Update()
        {
            SizeView();
            if (busy) return;
            if (panel == Panel.None) idle += Time.deltaTime;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (panel != Panel.None) panel = Panel.None;
                else if (changingRoof) { changingRoof = false; Rebuild(); }
                else panel = Panel.Settings;
                ClearGesture();
            }
            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);
                if (Input.touchCount > 1 || touch.phase == TouchPhase.Canceled) ClearGesture();
                else Pointer(touch.position,touch.phase == TouchPhase.Began,touch.phase == TouchPhase.Ended);
            }
            else Pointer(Input.mousePosition,Input.GetMouseButtonDown(0),Input.GetMouseButtonUp(0));
            if (busy) return;
            float t = Time.time;
            for (int i=0; i<pieces.Length; i++)
            {
                if (pieces[i] == null) continue;
                bool moving = dragging && held == i;
                pieces[i].position = moving ? DragPoint() : slots[i] + Vector3.up *
                    ((i == selected ? .42f : .055f) + .053f*Mathf.Sin(t*2.4f+i));
                float s = moving ? 1.13f : i == selected ? 1.09f : 1f;
                pieces[i].localScale = Vector3.one*s;
            }
            mino.position = RestPoint() + Vector3.up * (.025f * (1+Mathf.Sin(2.7f*t)));
            if (branch != null)
            {
                bool floating = game.step == Step.Fetch;
                branch.position = dragging && held == 4 ? DragPoint() :
                    (floating ? Drift : Dock) + Vector3.up * ((floating ? .09f : .045f)*Mathf.Sin(t*3));
                branch.rotation = Quaternion.Euler(0,17+4*Mathf.Sin(1.5f*t),0);
            }
        }

        Hit downHit;
        void Pointer(Vector2 p, bool press, bool release)
        {
            cursor = new Vector2(p.x, Screen.height-p.y);
            if (press)
            {
                down = cursor;
                idle = 0;
                downHit = HitAt(down);
                held = downHit >= Hit.Piece0 && downHit <= Hit.Piece3 ? (int)downHit - (int)Hit.Piece0 :
                    downHit == Hit.Stick && game.step == Step.Repair ? 4 : -1;
                dragging = false;
            }
            if (held >= 0 && (cursor-down).sqrMagnitude > 100*unit*unit) dragging = true;
            if (!release) return;
            int from = held;
            bool moved = dragging;
            Hit start = downHit, end = HitAt(cursor,moved ? from : -1);
            ClearGesture();
            if (moved)
            {
                if (from == 4 && end == Hit.Bridge) Repair();
                else if (game.step == Step.Launch && end == Hit.Otter) Rescue();
                else if (from < 4 && IsPiece(end)) Join(from,(int)end - (int)Hit.Piece0);
                else selected = -1;
                return;
            }
            if (start == end) Activate(end);
        }

        void Activate(Hit hit)
        {
            if (IsPiece(hit))
            {
                int i = (int)hit - (int)Hit.Piece0;
                if (selected == i) selected = -1;
                else if (selected < 0) { selected = i; fx.Note(0); }
                else if (!game.CanMerge(selected,i)) { selected = i; idle = 3f; fx.Note(0); }
                else Join(selected,i);
                return;
            }
            switch (hit)
            {
                case Hit.None: if (panel == Panel.None) selected = -1; return;
                case Hit.Audio: game.muted = !game.muted; fx.Muted = game.muted; IslandSave.Save(game); break;
                case Hit.Album: panel = Panel.Album; break;
                case Hit.Settings: panel = Panel.Settings; break;
                case Hit.Reset: panel = Panel.Reset; break;
                case Hit.Close: panel = Panel.None; break;
                case Hit.Confirm:
                    game = new IslandState { muted = game.muted };
                    panel = Panel.None;
                    changingRoof = inGarden = false;
                    IslandSave.Save(game,true);
                    Rebuild();
                    break;
                case Hit.Otter:
                    if (game.step == Step.Launch) { Rescue(); return; }
                    StartCoroutine(Celebrate(mino,0)); return;
                case Hit.Red: case Hit.Green:
                    if (!game.SetRoof(hit == Hit.Red ? 0 : 1)) return;
                    changingRoof = false;
                    IslandSave.Save(game);
                    Rebuild(); break;
                case Hit.Site0: case Hit.Site1: case Hit.Site2:
                    if (!game.PlaceHome((int)hit-(int)Hit.Site0)) return;
                    IslandSave.Save(game);
                    Rebuild();
                    StartCoroutine(Homecoming()); return;
                case Hit.Change:
                    changingRoof = !changingRoof;
                    Rebuild(); break;
                case Hit.Next:
                    if (!game.BeginBridge()) return;
                    IslandSave.Save(game);
                    Rebuild(); break;
                case Hit.Stick:
                    if (game.FetchBranch())
                    {
                        IslandSave.Save(game);
                        StartCoroutine(FindBranch());
                        return;
                    }
                    if (game.step == Step.Repair) { selected = 4; idle = 3; }
                    break;
                case Hit.Bridge: Repair(); return;
                case Hit.Visit: StartCoroutine(Visit()); return;
            }
            fx.Note(1);
        }

        void Join(int a,int b)
        {
            selected = -1;
            if (!game.Merge(a,b)) { idle = 3f; return; }
            IslandSave.Save(game);
            StartCoroutine(Combine(a,b));
        }
        void Rescue()
        {
            int i = game.RaftIndex;
            if (!game.Rescue()) return;
            IslandSave.Save(game);
            selected = -1;
            StartCoroutine(Sail(pieces[i]));
        }
        void Repair()
        {
            if (!game.FinishBridge()) return;
            IslandSave.Save(game);
            StartCoroutine(Fix());
        }

        static IEnumerator Ease(float duration, Action<float> action)
        {
            for (float t=0; t<duration; t+=Time.deltaTime)
            {
                action(Mathf.SmoothStep(0f,1f,t/duration));
                yield return null;
            }
            action(1);
        }
        static IEnumerator Move(Transform t,Vector3 to,float duration,float lift=0, int hops=1)
        {
            Vector3 from = t.position;
            yield return Ease(duration, u => t.position = Vector3.Lerp(from,to,u) +
                Vector3.up * (Mathf.Abs(Mathf.Sin(u*Mathf.PI*hops))*lift));
        }

        IEnumerator Celebrate(Transform actor,int notes)
        {
            busy = true;
            Burst(actor.position+Vector3.up*1.4f);
            fx.Note(notes);
            yield return Move(actor,actor.position,.54f,.58f,2);
            busy = false;
        }

        IEnumerator Combine(int a,int b)
        {
            busy = true;
            yield return Move(pieces[a],slots[b],.17f,.4f);
            Rebuild();
            fx.Note(game.pieces[b]+1);
            Burst(slots[b]+Vector3.up*.4f);
            yield return Ease(.32f,p=> pieces[b].localScale = Vector3.one*(.48f+.52f*p+.35f*Mathf.Sin(p*Mathf.PI)));
            busy = false;
        }

        IEnumerator Sail(Transform raft)
        {
            busy = true;
            fx.Note(1);
            raft.rotation = Quaternion.identity;
            raft.localScale = Vector3.one;
            Vector3 coast = new Vector3(-1,-.17f,1.93f);
            yield return Move(raft,coast,.64f,.6f);
            yield return Move(raft,new Vector3(-1,-.17f,2.86f),.49f,.08f);
            yield return Move(mino,raft.position+Vector3.up*.31f,.48f,.93f);
            fx.Note(3);
            Burst(mino.position+Vector3.up);
            Vector3 start = raft.position;
            yield return Ease(.87f,p=>
            {
                raft.position = Vector3.Lerp(start,coast,p)+Vector3.up*(.08f*Mathf.Sin(4*p*Mathf.PI));
                mino.position = raft.position+Vector3.up*.31f;
            });
            yield return Move(mino,Shore,.52f,.76f);
            Rebuild();
            yield return Celebrate(mino,4);
        }

        IEnumerator Homecoming()
        {
            busy = true;
            mino.position = Shore;
            fx.Note(2);
            yield return Ease(.47f,p=> hut.localScale=Vector3.one*(p+.26f*Mathf.Sin(p*Mathf.PI)));
            Vector3 side = sites[game.site] + new Vector3(game.site == 2 ? -1.94f : 1.94f,0,0);
            yield return Move(mino,side,.66f,.28f,3);
            yield return Move(mino,Door,.51f,.23f,2);
            yield return Celebrate(mino,4);
        }
        IEnumerator FindBranch()
        {
            busy = true;
            fx.Note(1);
            yield return Move(mino,new Vector3(4.79f,0,-4.75f),.79f,.27f,4);
            yield return Move(mino,new Vector3(4.79f,0,-1.09f),.47f,.28f,2);
            yield return Move(mino,Drift+new Vector3(0,-.32f,.45f),.62f,.52f);
            fx.Note(2);
            Vector3 from = mino.position, target = Dock+new Vector3(.1f,-.1f,1.1f);
            yield return Ease(1.06f,p=>
            {
                mino.position = Vector3.Lerp(from,target,p) + Vector3.right*(.91f*Mathf.Sin(p*Mathf.PI)) +
                    Vector3.up*(.3f*Mathf.Abs(Mathf.Sin(p*Mathf.PI*4)));
                branch.position = mino.position + new Vector3(0,.62f,-.5f);
            });
            yield return Move(branch,Dock,.25f,.1f);
            Burst(Dock);
            Rebuild();
            busy = false;
        }
        IEnumerator Fix()
        {
            busy = true;
            fx.Note(2);
            yield return Move(branch,Gap,.48f,.95f);
            Remove(ref branch);
            art.SetGarden(true);
            Burst(Gap);
            yield return Visit();
        }

        IEnumerator Visit()
        {
            busy = true;
            inGarden = !inGarden;
            Vector3 entrance = new Vector3(6,.15f,-2.32f), exit = new Vector3(6,.15f,3.37f);
            if (inGarden && Vector3.Distance(mino.position,Door)<.2f)
                yield return Move(mino,new Vector3(5.88f,0,-4.9f),.85f,.24f,4);
            yield return Move(mino,inGarden ? entrance : exit,.46f,.25f,2);
            yield return Move(mino,inGarden ? exit : entrance,.96f,.24f,4);
            if (!inGarden) yield return Move(mino,new Vector3(5.88f,0,-4.9f),.45f,.24f,2);
            yield return Move(mino,inGarden ? Flowers : Door,inGarden ? .38f : 1.12f,.25f,inGarden ? 2 : 5);
            yield return Celebrate(mino,4);
        }
    }
}
