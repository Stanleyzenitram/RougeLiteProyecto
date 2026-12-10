using System.Collections.Generic;
using UnityEngine;

namespace RogueLiteDemo
{
    public sealed class CampusSprites : MonoBehaviour
    {
        private static readonly Dictionary<string, Sprite[]> sheets = new Dictionary<string, Sprite[]>();
        private static readonly string[] enemyArt = { "Errante", "Compilador", "Virus", "Firewall", "Proyecto" };
        private SpriteRenderer face;
        private Camera view;
        private Transform actor;
        private PlayerController player;
        private BossController professor;
        private Sprite[] professorFrames;
        private float flashUntil;
        private Color tint = Color.white;

        private static Sprite[] Frames(string name, int columns = 1, int rows = 1)
        {
            if (sheets.TryGetValue(name, out Sprite[] cached))
                return cached;
            Texture2D texture = Resources.Load<Texture2D>("CampusPixels/" + name);
            texture.filterMode = FilterMode.Point;
            int w = texture.width / columns;
            int h = texture.height / rows;
            Sprite[] frames = new Sprite[rows * columns];
            for (int y = 0; y < rows; y++)
            for (int x = 0; x < columns; x++)
            {
                Rect rect = new Rect(x * w, (rows - y - 1) * h, w, h);
                frames[y * columns + x] = DemoAssets.Track(Sprite.Create(texture, rect, new Vector2(0.5f, 0), h,
                    0, SpriteMeshType.FullRect));
            }
            sheets.Add(name, frames);
            return frames;
        }

        public static CampusSprites Attach(Transform body, Transform actor, PlayerController player,
            EnemyDefinition enemy, Color color, float height)
        {
            foreach (MeshRenderer mesh in body.GetComponentsInChildren<MeshRenderer>())
                mesh.enabled = false;
            var go = new GameObject("Arte pixel", typeof(SpriteRenderer));
            go.transform.SetParent(body, false);
            go.transform.localScale = Vector3.one * height;
            var art = go.AddComponent<CampusSprites>();
            art.face = go.GetComponent<SpriteRenderer>();
            art.actor = actor;
            art.player = player;
            art.tint = color;
            art.face.color = color;
            art.face.sprite = player != null ? Frames("Reposo", 4, 8)[0] :
                Frames(enemy != null ? enemyArt[(int)enemy.archetype] : "Profesor")[0];
            return art;
        }

        public void Flash() => flashUntil = Time.time + 0.14f;

        public void BindProfessor(BossController boss)
        {
            if (boss.Zone.IsFinal) return;
            string[] sheetsByZone = { "Fausto", "Gioberty", "Santana", "Ivan" };
            professor = boss;
            professorFrames = Frames(sheetsByZone[boss.Zone.ThemeId], 4, 7);
            transform.localScale *= 1.45f;
            tint = Color.white;
            face.sprite = professorFrames[0];
        }

        private void AnimateProfessor()
        {
            int pose;
            switch (professor.State)
            {
                case BossState.Windup: pose = 2; break;
                case BossState.Cast: pose = 3; break;
                case BossState.PhaseShift: pose = 4; break;
                case BossState.Dead: pose = 6; break;
                default: pose = professor.PlanarVelocity.sqrMagnitude > 0.1f ? 1 : 0; break;
            }
            if (Time.time < flashUntil && professor.State != BossState.Dead)
                pose = 5;
            int frame = (int)(professor.StateTime * 8);
            face.sprite = professorFrames[pose * 4 + (pose == 6 ? Mathf.Min(frame, 3) : frame % 4)];
        }

        public static void ResetCache() => sheets.Clear();

        public static void PlaceCampusSprite(Transform parent, string piece, Vector3 position, float height,
            float collisionRadius = 0f)
        {
            var go = new GameObject(piece, typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(42f, 0f, 0f);
            go.transform.localScale = Vector3.one * height;
            go.GetComponent<SpriteRenderer>().sprite = Frames(piece)[0];

            if (collisionRadius > 0f && GameManager.Instance != null)
                GameManager.Instance.RegisterObstacle(go.transform.position, collisionRadius, true);
        }

        private void LateUpdate()
        {
            if (view == null) view = Camera.main;
            if (view == null) return;
            transform.rotation = view.transform.rotation;
            face.color = Time.time < flashUntil ? Color.red : tint;
            if (player == null)
            {
                face.flipX = Vector3.Dot(actor.forward, view.transform.right) < 0;
                if (professor != null) AnimateProfessor();
                return;
            }
            if (player.IsDead)
            {
                transform.Rotate(0, 0, 78);
                return;
            }
            bool attack = player.IsAttacking || player.IsPowerCasting;
            bool moving = player.IsDashing || player.PlanarVelocity.sqrMagnitude > 0.15f;
            int columns = attack ? 6 : moving ? 7 : 4;
            string name = attack ? "Ataque" : moving ? "Carrera" : "Reposo";
            Vector3 toward = view.transform.position - actor.position;
            toward.y = 0;
            int direction = (8 + Mathf.RoundToInt(-Vector3.SignedAngle(toward, actor.forward, Vector3.up) / 45f)) % 8;
            float progress = player.IsAttacking ? player.AttackProgress : player.PowerCastProgress;
            int frame = attack ? Mathf.Min(columns - 1, (int)(progress * columns)) :
                (int)(Time.time * (moving ? 12 : 5)) % columns;
            face.sprite = Frames(name, columns, 8)[direction * columns + frame];
        }

        public static void Pave(Transform parent, float angle, float width, float length, float y)
        {
            var go = new GameObject("Adoquines", typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            Quaternion rotation = Quaternion.Euler(90f, angle, 0);
            go.transform.localRotation = rotation;
            go.transform.localPosition = Vector3.up * y - rotation * Vector3.up * (length / 2);
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = Frames("Adoquines")[0];
            renderer.sortingOrder = -10;
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = new Vector2(width, length);
        }

        public static void PlantTree(Transform parent, Vector3 position, int variant)
        {
            var go = new GameObject("Árbol", typeof(SpriteRenderer), typeof(Billboard));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = Vector3.one * 4.5f;
            var tree = go.GetComponent<SpriteRenderer>();
            tree.sprite = Frames("Arboleda", 8)[variant];
            tree.color = new Color(0.55f, 0.60f, 0.67f);
        }
    }
}
