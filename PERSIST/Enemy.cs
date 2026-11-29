using System;
using System.Buffers.Text;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Autofac.Features.Metadata;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended.Gui.Controls;
using MonoGame.Extended.Sprites;
using MonoGame.Extended.Timers;

namespace HellGame
{
    public abstract class Enemy
    {
        // for enemies with only one HitBox, GetHitBox should just return the HitBox and ignore the input
        // for enemies with multiple HitBoxes, GetHitBox should use the input to compute which one to return
        public abstract Rectangle GetHitBox(Rectangle input);
        public abstract void LoadAssets(Texture2D sprite);
        public abstract void Update(GameTime gameTime);
        public abstract void Draw(SpriteBatch spriteBatch);
        public abstract void DebugDraw(SpriteBatch spriteBatch, Texture2D blue);
        public abstract bool CheckCollision(Rectangle input);
        public virtual void Damage(float damage)
        {
            // this method is only needed for attackable enemies
            // non-attackable enemies (e.g. projectiles) should not override this empty function
        }
        public virtual void Interact()
        {
            // this method is only needed for non-hurtful interactable enemies
            // regular enemies should not override this empty function.
        }
        public virtual void FlashDestroy()
        {
            // this method is only for hurtful switch blocks
            // nobody else should override this empty function
        }

        public virtual void OnDamage()
        {
            // this method is intended for projectiles that detroy themselves when they hit the player
            // but really any enemy COULD overwrite this with something if they wanted to
            // if it is not overwritten, it is an empty function.
        }

        public virtual Vector2 GetPlayerPos()
        {
            if (player == null)
                throw new System.NullReferenceException("enemy needs a player ref before calling GetPlayerPos()");

            return player.GetPos();
        }

        // generic methods
        public void SmoothMove(GameTime gameTime, Vector2 target, float delta)
        {
            float frame_factor = 60 * (float)gameTime.ElapsedGameTime.TotalSeconds;

            float x_dif = target.X - pos.X;
            float y_dif = target.Y - pos.Y;

            pos.X += x_dif / (delta / frame_factor);
            pos.Y += y_dif / (delta / frame_factor);

            if (Math.Abs(x_dif) < 2)
                pos.X = target.X;

            if (Math.Abs(y_dif) < 2)
                pos.Y = target.Y;
        }

        public float GentleFloat(float timer, float base_y, float amplitude=4, float speed=2)
        {
            // returns a y value that results in the enemy gently floating up and down
            float oset = amplitude * (float)Math.Sin(timer * speed);
            return base_y + oset;
        }

        protected Level root;
        protected Player player = null;
        public Room room { get; set; } = null;
        protected Vector2 pos;
        public Vector2 Pos { get => pos; }
        public bool hurtful { get; protected set; } = true;
        public bool pogoable { get; protected set; } = true;
        public bool super_pogo { get; protected set; } = false;
        public bool destroy_projectile { get; protected set; } = true;
    }

    // regular enemies
    
    // tutorial
    public class Slime : Enemy
    {
        Texture2D sprite;
        protected float hp = 4f;
        private Rectangle frame = new Rectangle(0, 0, 32, 32);
        protected float vsp = 0f;
        private float grav = 0.12f;
        private float hspeed = 1f;
        protected float bounce_counter = 2f;
        private float bounce_threshhold = 3f;
        protected int hdir = 1;
        private int h_oset = 8;
        private int v_oset = 20;
        protected bool damaged = false;
        protected float damaged_timer = 0f;
        protected Random rnd = new Random();

        private SleepFX sleepFX;
        private bool sleep;
        protected bool sleep_possible = true;

        private bool airborne = false;

        public Slime(Vector2 pos, Level root)
        {
            this.pos = pos;
            this.root = root;
            hurtful = true;
            pogoable = true;
        }

        public float HP
        { get { return hp; } set { hp = value; } }

        public Rectangle PositionRectangle
        { get { return new Rectangle((int)pos.X, (int)pos.Y, 32, 32); } }

        public Rectangle HitBox
        { get { return new Rectangle((int)pos.X + h_oset, (int)pos.Y + v_oset, 32 - (h_oset * 2), 32 - v_oset); } }

        public override Rectangle GetHitBox(Rectangle input)
        {
            return HitBox;
        }

        public override void LoadAssets(Texture2D sprite)
        {
            this.sprite = sprite;

            sleepFX = new SleepFX(root.particle_img, root, this);
        }

        public override void Update(GameTime gameTime)
        {
            Vector2 player_pos = new Vector2(root.player.HitBox.X, root.player.HitBox.Y);
            float dist_x = Math.Abs(pos.X - player_pos.X);
            float dist_y = Math.Abs(pos.Y - player_pos.Y);

            vsp += grav;

            if (bounce_counter >= bounce_threshhold)
            {
                vsp = -3;
            }

            float vsp_col_check = vsp * (float)gameTime.ElapsedGameTime.TotalSeconds * 60;
            if (vsp_col_check > 0)
                vsp_col_check += 1;
            else
                vsp_col_check -= 1;

            Wall vcheck = root.SimpleCheckCollision(new Rectangle(HitBox.X, (int)(HitBox.Y + vsp_col_check), HitBox.Width, HitBox.Height));

            sleep = (dist_x > 100 || dist_y > 100) && vcheck != null && sleep_possible;
            airborne = vcheck == null;

            if (vcheck != null)
            {
                if (vsp < 0)
                    pos.Y = vcheck.bounds.Bottom - v_oset;
                else
                    pos.Y = vcheck.bounds.Top - 32;
                vsp = 0;

                if (!sleep)
                {
                    hdir = Math.Sign(root.player.HitBox.X - pos.X - 8);
                    if (hdir == 0)
                        hdir = 1;
                }
            }
            else
            {
                bounce_counter = 0;
                frame.X = 96;
                float x_displacement = hspeed * hdir;
                if (damaged)
                    x_displacement += (float)rnd.NextDouble() * (rnd.Next(0, 1) - 0.5f);

                float hsp_col_check = x_displacement * (float)gameTime.ElapsedGameTime.TotalSeconds * 60;
                if (hsp_col_check > 0)
                    hsp_col_check += 1;
                else
                    hsp_col_check -= 1;

                Wall hcheck = root.SimpleCheckCollision(new Rectangle((int)(HitBox.X + hsp_col_check), HitBox.Y, HitBox.Width, HitBox.Height));

                if (hcheck != null)
                {
                    if (hdir == -1)
                    {
                        pos.X = hcheck.bounds.Right - h_oset;
                    }
                    else
                    {
                        pos.X = hcheck.bounds.Left - 32 + h_oset;
                    }
                }
                else
                {
                    pos.X += x_displacement * (float)gameTime.ElapsedGameTime.TotalSeconds * 60;
                }
            }

            pos.Y += vsp * (float)gameTime.ElapsedGameTime.TotalSeconds * 60;

            if (vcheck != null && !sleep)
            {
                frame.X = 32 * ((int)bounce_counter % 2);
                bounce_counter += 1.5f * (float)gameTime.ElapsedGameTime.TotalSeconds;
            }

            if (!damaged)
            {
                frame.Y = 16 * -(hdir - 1);
            }
            else
            {
                frame.Y = 64 + (16 * -(hdir - 1));
                damaged_timer += (float)gameTime.ElapsedGameTime.TotalSeconds;
                if (damaged_timer > 0.1)
                    damaged = false;
            }

            if (sleep)
            {
                sleepFX.trail_off = false;

                sleepFX.Update(gameTime);
                frame.X = 64;
                if (hdir == 1)
                    frame.Y = 0;
                else
                    frame.Y = 32;
            }
            else if (!sleepFX.trailed_off)
            {
                sleepFX.Update(gameTime);
                sleepFX.trail_off = true;
            }
            else
            {
                sleepFX.ResetZs();
            }
                

        }

        public override void Damage(float damage)
        {
            hp -= damage;

            float pitch = (0.5f - (float)rnd.NextDouble()) / 1.2f;


            if (hp <= 0)
            {
                root.RemoveEnemy(this);
                SlimeFX particle = new SlimeFX(new Vector2(PositionRectangle.X, PositionRectangle.Y), root.particle_img, root);
                root.AddFX(particle);

                pitch = -0.7f;
            }

            bounce_counter = 1;
            vsp = -1;
            hdir = -Math.Sign(root.player.HitBox.X - pos.X - 8);
            if (hdir == 0)
                hdir = 1;

            damaged = true;
            damaged_timer = 0;

            
            root.audio_manager.PlaySound("swat", pitch, root.audio_manager.slime_volume);
        }

        public override void DebugDraw(SpriteBatch spriteBatch, Texture2D blue)
        {
            spriteBatch.Draw(blue, HitBox, Color.Blue * 0.3f);
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            spriteBatch.Draw(sprite, PositionRectangle, frame, Color.White);
            if (sleep)
                sleepFX.Draw(spriteBatch);
            else if (!sleepFX.trailed_off && !airborne)
                sleepFX.Draw(spriteBatch);
        }

        public override bool CheckCollision(Rectangle input)
        {
            return HitBox.Intersects(input);
        }

        public void SetSpeed(float speed)
        {
            hspeed = speed;
        }

        public void SetTimer(float timer)
        {
            bounce_threshhold = timer;
        }
    }

    public class EyeSwitch : Enemy
    {
        private Texture2D sprite;
        private Rectangle bounds;
        public bool two = true;
        private Rectangle eye = new Rectangle(0, 0, 3, 3);

        private Color drawColor = Color.Red;
        private Color pupilColor = Color.DarkRed;
        private bool damaged = false;
        private float dmg_timer = 0f;
        private Random rnd = new Random();

        public bool disabled
        { get; private set; }

        public EyeSwitch(Rectangle bounds, Player player, Level root)
        {
            this.bounds = bounds;
            this.root = root;
            hurtful = false;
            pogoable = true;
            this.player = player;
        }

        public override void LoadAssets(Texture2D sprite)
        {
            this.sprite = sprite;
            this.room = root.RealGetRoom(new Vector2(bounds.X, bounds.Y));
        }

        public override void Update(GameTime gameTime)
        {
            // animate the pupil
            var temp = player.GetPos();
            int xdiff = bounds.X + 2 + (int)(0.13f * (temp.X + 16 - bounds.X + 6));
            int ydiff = bounds.Y + 4 + (int)(0.13f * (temp.Y + 16 - bounds.Y + 6));

            eye.X = xdiff;
            eye.Y = ydiff;

            eye.X = Math.Clamp(eye.X, bounds.X + 1, bounds.X + bounds.Width - 1 - eye.Width);
            eye.Y = Math.Clamp(eye.Y, bounds.Y + 1, bounds.Y + bounds.Width - 1 - eye.Width);


            // flash white when damaged
            if (damaged)
            {
                drawColor = Color.White;
                pupilColor = Color.Blue;

                dmg_timer += (float)gameTime.ElapsedGameTime.TotalSeconds;
                if (dmg_timer >= 0.08f)
                {
                    damaged = false;
                    dmg_timer = 0;
                }    
            }
            else if (disabled)
            {
                drawColor = Color.Black;
                pupilColor = Color.Black;
            }
            else
            {
                drawColor = Color.Red;
                pupilColor = Color.DarkRed;
            }
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            spriteBatch.Draw(sprite, bounds, drawColor);
            spriteBatch.Draw(sprite, eye, pupilColor);
        }

        public override void DebugDraw(SpriteBatch spriteBatch, Texture2D blue)
        {
            //throw new NotImplementedException();
        }

        public override void Damage(float damage)
        {
            if (disabled)
                return;

            root.Switch(room, two);
            damaged = true;

            float pitch = (0.7f - (float)rnd.NextDouble()) / 1.2f;
            root.audio_manager.PlaySound("swat", pitch, root.audio_manager.eye_volume);
        }

        public override Rectangle GetHitBox(Rectangle input)
        {
            return bounds;
        }

        public override bool CheckCollision(Rectangle input)
        {
            return bounds.Intersects(input);
        }

        public void SetDisabled(bool d)
        {
            disabled = d;
        }
    }

    // styx
    public class Walker : Enemy
    {
        Texture2D sprite;
        Texture2D vfx_sprite;

        private int h_oset = 9;
        private int v_oset = 15;
        private float animation_timer = 0f;
        private bool flash = false;
        private float flash_timer = 0f;

        private Rectangle frame = new Rectangle(0, 0, 32, 32);

        private int dir = -1;
        private float hsp = 1f;
        private float grav = 0.211f;
        private float vsp = 0f;

        private float hp = 4f;

        private int shake_xoset = 0;
        private int shake_yoset = 0;

        private Random rnd = new Random();

        public Rectangle PositionRectangle
        { get { return new Rectangle((int)pos.X, (int)pos.Y, 32, 32); } }

        public Rectangle HitBox
        { get { return new Rectangle((int)pos.X + h_oset, (int)pos.Y + v_oset, 32 - (h_oset * 2), 32 - v_oset); } }

        public Rectangle front_check
        { get { return new Rectangle(HitBox.X + (HitBox.Width * (dir + 1) / 2) + dir, HitBox.Y + HitBox.Height + 1, 1, 1); } }

        public Rectangle back_check
        { get { return new Rectangle(HitBox.X + (HitBox.Width * (dir - 1) / -2) + dir, HitBox.Y + HitBox.Height + 1, 1, 1); } }

        public Walker(Vector2 pos, Level root)
        {
            this.pos = pos;
            this.root = root;
            hurtful = true;
            pogoable = true;
        }

        public override void LoadAssets(Texture2D sprite)
        {
            this.sprite = sprite;
            vfx_sprite = sprite;
        }

        public override void Update(GameTime gameTime)
        {
            //Room current = root.RealGetRoom(temp);
            Room home = root.RealGetRoom(pos);

            if (home != null)
                if (home.bounds.Intersects(root.player.HitBox))
                    ActualUpdate(gameTime);
        }

        public override void Damage(float damage)
        {
            flash = true;
            flash_timer = 0;

            //root.AddFX(new MushroomFX(new Vector2(pos.X + 16, pos.Y + 16), vfx_sprite, root, new Vector2(-0.64f ,-0.8f)));
            //root.AddFX(new MushroomFX(new Vector2(pos.X + 16, pos.Y + 16), vfx_sprite, root, new Vector2(0.6f, -0.9f)));
            //root.AddFX(new MushroomFX(new Vector2(pos.X + 16, pos.Y + 16), vfx_sprite, root, new Vector2(0.2f, -0.8f)));

            hp -= damage;

            if (hp <= 0)
            {
                root.RemoveEnemy(this);

                root.AddFX(new MushroomFX(new Vector2(pos.X + 16, pos.Y + 16), vfx_sprite, root, new Vector2(-0.64f, -0.8f)));
                root.AddFX(new MushroomFX(new Vector2(pos.X + 16, pos.Y + 16), vfx_sprite, root, new Vector2(0.6f, -0.9f)));
                root.AddFX(new MushroomFX(new Vector2(pos.X + 16, pos.Y + 16), vfx_sprite, root, new Vector2(0.2f, -0.8f)));
            }

        }

        public override void DebugDraw(SpriteBatch spriteBatch, Texture2D blue)
        {
            spriteBatch.Draw(blue, HitBox, Color.Blue * 0.3f);
            spriteBatch.Draw(blue, front_check, Color.Blue * 0.3f);
            spriteBatch.Draw(blue, back_check, Color.Blue * 0.3f);
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            Rectangle draw_rectangle = new Rectangle(PositionRectangle.X + shake_xoset, PositionRectangle.Y, PositionRectangle.Width, PositionRectangle.Height);

            spriteBatch.Draw(sprite, draw_rectangle, frame, Color.White);

            if (flash)
            {
                var flash_frame = new Rectangle(frame.X, frame.Y + 64, frame.Width, frame.Height);
                spriteBatch.Draw(sprite, draw_rectangle, flash_frame, Color.White * 0.4f);
            }
        }

        public override Rectangle GetHitBox(Rectangle input)
        {
            return HitBox;
        }

        public override bool CheckCollision(Rectangle input)
        {
            return input.Intersects(HitBox);
        }

        private void Animate(GameTime gameTime)
        {
            animation_timer += 8 * (float)gameTime.ElapsedGameTime.TotalSeconds;

            frame.X = 32 * ((int)animation_timer % 4);

            frame.Y = 16 * (dir + 1);
        }

        private void ActualUpdate(GameTime gameTime)
        {
            Wall ledge_check = root.SimpleCheckCollision(front_check);
            Wall ledge_check_back = root.SimpleCheckCollision(back_check);

            if (ledge_check == null && ledge_check_back != null)
                dir *= -1;


            float xdiff = dir * hsp * (float)gameTime.ElapsedGameTime.TotalSeconds * 60;

            Wall hcheck = root.SimpleCheckCollision(new Rectangle((int)(HitBox.X + xdiff), HitBox.Y, HitBox.Width, HitBox.Height));

            if (hcheck != null)
            {
                if (dir == 1)
                    pos.X = hcheck.bounds.Left - 32 + h_oset;
                if (dir == -1)
                    pos.X = hcheck.bounds.Right - h_oset;
                dir *= -1;
            }
            else
                pos.X += xdiff;

            float vdiff = vsp + (grav * (float)gameTime.ElapsedGameTime.TotalSeconds * 60);

            if (vdiff > 0)
                vdiff += 1;
            else
                vdiff -= 1;

            Wall vcheck = root.SimpleCheckCollision(new Rectangle(HitBox.X, (int)(HitBox.Y + vdiff), HitBox.Width, HitBox.Height));

            if (vcheck != null)
            {
                pos.Y = vcheck.bounds.Top - 32;
                vsp = 0;
            }
            else
            {
                vsp += grav;
                pos.Y += vsp;
            }

            if (flash)
            {
                flash_timer += (float)gameTime.ElapsedGameTime.TotalSeconds;
                if (flash_timer > 0.1f)
                {
                    flash = false;
                    flash_timer = 0f;
                }

                shake_xoset = (int)((rnd.Next(0, 2) - 0.5f) * 2);
                shake_yoset = (int)((rnd.Next(0, 2) - 0.5f) * 2);
            }

            else
            {
                shake_xoset = 0;
                shake_yoset = 0;
            }


            Animate(gameTime);
        }
    }

    public class Trampoline : Enemy
    {
        Texture2D sprite;
        private int h_oset = 4;
        private int v_oset = 22;
        private float flash_timer = 0f;

        private Rectangle frame = new Rectangle(128, 0, 32, 32);
        private Random rnd = new Random();

        public bool flash
        { get; set; } = false;

        public Rectangle PositionRectangle
        { get { return new Rectangle((int)pos.X, (int)pos.Y, 32, 32); } }

        public Rectangle HitBox
        { get { return new Rectangle((int)pos.X + h_oset, (int)pos.Y + v_oset - 3, 32 - (h_oset * 2), 32 - v_oset); } }


        public Trampoline(Vector2 pos, Level root)
        {
            this.pos = pos;
            this.root = root;
            hurtful = true;
            pogoable = true;
            super_pogo = true;
        }

        public override void LoadAssets(Texture2D sprite)
        {
            this.sprite = sprite;
        }

        public override void Update(GameTime gameTime)
        {
            if (flash)
            {
                flash_timer += (float)gameTime.ElapsedGameTime.TotalSeconds;
                if (flash_timer > 0.1f)
                    flash = false;
            }
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            spriteBatch.Draw(sprite, PositionRectangle, frame, Color.White);

            if (flash)
                spriteBatch.Draw(sprite, PositionRectangle, new Rectangle(frame.X + 32, frame.Y, frame.Width, frame.Height), Color.White * 0.4f);
        }

        public override void Damage(float damage)
        {
            flash = true;
            flash_timer = 0f;

            int particle_oset = rnd.Next(0, 5);

            root.AddFX(new MushroomFX(new Vector2(pos.X + 15, pos.Y + 18), sprite, root, new Vector2(-1.2f, -1.1f)));
            root.AddFX(new MushroomFX(new Vector2(pos.X + 17, pos.Y + 16), sprite, root, new Vector2(0.8f, -1.5f)));
            root.AddFX(new MushroomFX(new Vector2(pos.X + 14 + particle_oset, pos.Y + 18), sprite, root, new Vector2(0.2f, -1.3f)));
        }

        public override void DebugDraw(SpriteBatch spriteBatch, Texture2D blue)
        {
            spriteBatch.Draw(blue, HitBox, Color.Red * 0.3f);
        }

        public override bool CheckCollision(Rectangle input)
        {
            return input.Intersects(HitBox);
        }

        public override Rectangle GetHitBox(Rectangle input)
        {
            return HitBox;
        }
    }

    public class GhostBlock : Enemy
    {
        private Rectangle frame;
        private Texture2D img;
        private Texture2D black;

        private Rectangle HitBox;

        private bool flash = true;
        private bool self_destruct = false;
        private float flash_timer = 0f;

        public GhostBlock(Vector2 pos, Level root, Rectangle frame)
        {
            this.pos = pos;
            this.root = root;
            this.frame = frame;
            hurtful = true;
            pogoable = false;

            HitBox = new Rectangle((int)pos.X, (int)pos.Y, 16, 16);
        }

        public override Rectangle GetHitBox(Rectangle input)
        {
            return HitBox;
        }
        public override void LoadAssets(Texture2D sprite)
        {
            img = sprite;
            this.black = root.black;
        }
        public override void Update(GameTime gameTime)
        {
            if (flash)
            {
                flash_timer += (float)gameTime.ElapsedGameTime.TotalSeconds;
                if (flash_timer >= 0.08f)
                {
                    flash = false;
                    flash_timer = 0f;
                    if (self_destruct)
                        root.RemoveEnemy(this);
                }
            }
        }
        public override void Draw(SpriteBatch spriteBatch)
        {
            if (root.cutscene)
                flash = false;

            spriteBatch.Draw(img, HitBox, frame, Color.White);

            if (flash)
                spriteBatch.Draw(black, HitBox, Color.White * 0.6f);
        }
        public override void DebugDraw(SpriteBatch spriteBatch, Texture2D blue)
        {

        }
        public override bool CheckCollision(Rectangle input)
        {
            return input.Intersects(HitBox);
        }
        public override void FlashDestroy()
        {
            flash = true;
            self_destruct = true;
            flash_timer = 0f;
        }
    }


    // bosses and mini-bosses

    // tutorial
    public class BigSlime : Enemy
    {
        private Texture2D sprite;
        private Rectangle frame = new Rectangle(0, 128, 96, 64);
        private float bounce_counter = 0f;
        private float vsp = 0f;
        private float grav = 0.1f;
        private int hdir = 1;
        private float hspeed = 1f;
        public bool sleep = true;
        private bool wakeup_ready = false;
        private Rectangle wakeup_rectangle = new Rectangle(880, 960, 24, 32);
        new private TutorialLevel root;
        private float hp = 21f;
        private int max_hp = 21;
        private bool damaged = false;
        private float damaged_timer = 0f;
        private bool airborne = false;
        public bool shake = false;
        private Random rnd = new Random();
        private SleepFX sleepFX;
        public bool up = false;

        public BigSlime(Vector2 pos, Player player, TutorialLevel root)
        {
            this.pos = pos;
            this.player = player;
            this.root = root;
            pogoable = true;
            hurtful = true;
        }

        public Rectangle PositionRectangle
        { get { return new Rectangle((int)pos.X - 48, (int)pos.Y - 8, 96, 64); } }

        public Rectangle HitBox
        { get { return new Rectangle((int)pos.X - 32, (int)pos.Y + 20, 64, 28); } }

        public override void LoadAssets(Texture2D sprite)
        {
            this.sprite = sprite;
            sleepFX = new SleepFX(root.particle_img, root, this);
        }

        public override void Update(GameTime gameTime)
        {
            if (sleep)
                Sleep(gameTime);
            else
                ActualUpdate(gameTime);
        }

        private void ActualUpdate(GameTime gameTime)
        {
            root.GetBossHP(hp, max_hp);
            sleepFX.trail_off = true;
            sleepFX.Update(gameTime);

            bounce_counter += (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (bounce_counter >= 4f)
                bounce_counter = 0f;

            vsp += grav;

            if (bounce_counter >= 2)
                vsp = -3.1f;

            float vsp_col_check = vsp * (float)gameTime.ElapsedGameTime.TotalSeconds * 60;
            if (vsp_col_check > 0)
                vsp_col_check += 1;
            else
                vsp_col_check -= 1;

            Wall vcheck = root.SimpleCheckCollision(new Rectangle(HitBox.X, (int)(HitBox.Y + vsp_col_check), HitBox.Width, HitBox.Height));
            airborne = vcheck == null;

            if (vcheck != null)
            {
                if (vsp < 0)
                    pos.Y = vcheck.bounds.Bottom - 16;
                else
                    pos.Y = vcheck.bounds.Top - 48;
                vsp = 0;

                hdir = Math.Sign(root.player.HitBox.X - pos.X);
                if (hdir == 0)
                    hdir = 1;

                frame.X = 96 * ((int)bounce_counter % 2);

                if (hdir == -1)
                    frame.Y = 192;
                else
                    frame.Y = 128;
            }
            else
            {
                bounce_counter = 0;

                if (hdir == -1)
                    frame.Y = 192;
                else
                    frame.Y = 128;

                frame.X = 192;

                float x_displacement = hspeed * hdir;

                float hsp_col_check = x_displacement * (float)gameTime.ElapsedGameTime.TotalSeconds * 60;
                if (hsp_col_check > 0)
                    hsp_col_check += 1;
                else
                    hsp_col_check -= 1;

                Wall hcheck = root.SimpleCheckCollision(new Rectangle((int)(HitBox.X + hsp_col_check), HitBox.Y, HitBox.Width, HitBox.Height));

                if (hcheck != null)
                {
                    if (hdir == -1)
                    {
                        pos.X = hcheck.bounds.Right + 32;
                    }
                    else
                    {
                        pos.X = hcheck.bounds.Left - 32;
                    }
                }
                else
                {
                    pos.X += x_displacement * (float)gameTime.ElapsedGameTime.TotalSeconds * 60;
                }
            }

            pos.Y += vsp;

            if (damaged)
            {
                damaged_timer += (float)gameTime.ElapsedGameTime.TotalSeconds;
                if (damaged_timer > 0.1)
                    damaged = false;
            }
        }

        private void Sleep(GameTime gameTime)
        {
            frame.X = 192;
            frame.Y = 0;

            if (player.HitBox.Intersects(wakeup_rectangle))
                wakeup_ready = true;
            else if (wakeup_ready && player.GetPos().X > wakeup_rectangle.X)
                root.WakeUpSlime(this, gameTime);
            else if (wakeup_ready)
                wakeup_ready = false;

            sleepFX.Update(gameTime);
            sleepFX.trail_off = false;
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            if (shake)
            {
                Rectangle draw_rectangle = new Rectangle(PositionRectangle.X + (int)(rnd.Next(0, 6) - 3f) * 2,
                                                         PositionRectangle.Y + (int)(rnd.Next(0, 2) - 0.5f) * 2,
                                                         PositionRectangle.Width,
                                                         PositionRectangle.Height);
                spriteBatch.Draw(sprite, draw_rectangle, frame, Color.White);
            }
            else if (!damaged)
                spriteBatch.Draw(sprite, PositionRectangle, frame, Color.White);
            else
            {
                var temp = new Rectangle(frame.X, frame.Y + 128, frame.Width, frame.Height);
                spriteBatch.Draw(sprite, PositionRectangle, frame, Color.White * 0.76f);
                spriteBatch.Draw(sprite, PositionRectangle, temp, Color.White * 0.24f);
            }

            if (sleep)
                sleepFX.Draw(spriteBatch);
            else if (!sleepFX.trailed_off)
                sleepFX.Draw(spriteBatch);
        }

        public override void DebugDraw(SpriteBatch spriteBatch, Texture2D blue)
        {
            if (airborne)
            {
                spriteBatch.Draw(blue, HitBox, Color.Blue * 0.3f);
                spriteBatch.Draw(blue, JumpingHB1, Color.Blue * 0.3f);
            }
            else if ((int)bounce_counter % 2 == 0)
            {
                // spriteBatch.Draw(blue, HurtBox, Color.Red * 0.3f);
                spriteBatch.Draw(blue, HitBox, Color.Blue * 0.3f);
                spriteBatch.Draw(blue, IdleHB1, Color.Blue * 0.3f);
                spriteBatch.Draw(blue, IdleHB2, Color.Blue * 0.3f);
                spriteBatch.Draw(blue, IdleHB3, Color.Blue * 0.3f);
            }
            else
            {
                spriteBatch.Draw(blue, HitBox, Color.Blue * 0.3f);
                spriteBatch.Draw(blue, SquishedHB1, Color.Blue * 0.3f);
                spriteBatch.Draw(blue, SquishedHB2, Color.Blue * 0.3f);
            }
        }

        public override void Damage(float damage)
        {
            hp -= damage;
            damaged = true;
            damaged_timer = 0;

            if (hp <= 0)
            {
                //root.DefeatSime(this);
                root.SplitSlime(this);
                root.ResetBossHP();
            }

            float pitch = (0.1f - (float)rnd.NextDouble()) / 1.2f;

            root.audio_manager.PlaySound("swat", pitch, root.audio_manager.slime_volume);
        }

        public void UpdateSleepFX(GameTime gameTime)
        {
            if (sleep)
                sleepFX.Update(gameTime);
            else if (!sleepFX.trailed_off)
            {
                sleepFX.Update(gameTime);
                sleepFX.trail_off = true;
            }
        }
        
        public override Rectangle GetHitBox(Rectangle input)
        {
            if (input == new Rectangle(0, 0, 0, 0))
                return HitBox;

            if (airborne)
                return HitBox;
            else if ((int)bounce_counter % 2 == 0)
            {
                if (input.Intersects(IdleHB1))
                    return IdleHB1;
                if (input.Intersects(IdleHB3))
                    return IdleHB3;
                if (input.Intersects(HitBox))
                    return HitBox;
                return IdleHB2;
            }
            else
            {
                if (input.Intersects(SquishedHB1))
                    return SquishedHB1;
                if (input.Intersects(HitBox))
                    return HitBox;
                return SquishedHB2;
            }
        }

        public override bool CheckCollision(Rectangle input)
        {
            if (airborne)
                return HitBox.Intersects(input) || JumpingHB1.Intersects(input);
            else if ((int)bounce_counter % 2 == 0)
                return HitBox.Intersects(input) || IdleHB1.Intersects(input) || IdleHB2.Intersects(input) || IdleHB3.Intersects(input);
            else
                return HitBox.Intersects(input) || SquishedHB1.Intersects(input) || SquishedHB2.Intersects(input);
        }

        public Rectangle IdleHB1
        { get { return new Rectangle((int)pos.X - 18, (int)pos.Y + 8, 36, 12); } }

        public Rectangle IdleHB2
        { get { return new Rectangle((int)pos.X - 35, (int)pos.Y + 24, 70, 20); } }

        public Rectangle IdleHB3
        { get { return new Rectangle((int)pos.X - 24, (int)pos.Y + 12, 48, 8); } }

        public Rectangle SquishedHB1
        { get { return new Rectangle((int)pos.X - 23, (int)pos.Y + 14, 46, 14); } }

        public Rectangle SquishedHB2
        { get { return new Rectangle((int)pos.X - 37, (int)pos.Y + 26, 74, 16); } }

        public Rectangle JumpingHB1
        { get { return new Rectangle((int)pos.X - 28, (int)pos.Y, 56, 32); } }
    }

    public class BabySlime : Slime
    {
        TutorialLevel tut_root;

        public BabySlime(Vector2 pos, Level root, TutorialLevel tut_root) : base(pos, root)
        {
            this.tut_root = tut_root;

            sleep_possible = false;
            hdir = -Math.Sign(root.player.HitBox.X - pos.X - 8);
            if (hdir == 0)
                hdir = 1;
        }

        public override void Damage(float damage)
        {
            hp -= damage;
            if (hp <= 0)
            {
                root.RemoveEnemy(this);
                SlimeFX particle = new SlimeFX(new Vector2(PositionRectangle.X, PositionRectangle.Y), root.particle_img, root);
                root.AddFX(particle);
                tut_root.DefeatSime();
            }

            bounce_counter = 1;
            vsp = -1;
            hdir = -Math.Sign(root.player.HitBox.X - pos.X - 8);
            if (hdir == 0)
                hdir = 1;

            damaged = true;
            damaged_timer = 0;

            float pitch = (0.5f - (float)rnd.NextDouble()) / 1.2f;

            root.audio_manager.PlaySound("swat", pitch, root.audio_manager.slime_volume);
        }
    }

    public class Lukas_Tutorial : Enemy
    {
        private Texture2D sprite;
        private Rectangle frame = new Rectangle(0, 0, 32, 32);
        private float hp = 17;
        private int max_hp = 17;
        new private TutorialLevel root;

        private List<Lukas_Projectile> projectiles = new List<Lukas_Projectile>();

        // movement fields
        private float hsp = 0f;
        private float vsp = 0f;
        private int loc_one = 0;
        private int loc_two = 0;
        private int y_one = 0;
        private int y_two = 0;
        private bool teleported = true;
        private bool hurt = false;
        private float hurt_timer = 0f;
        private float hurt_threshhold = 2.7f;
        private float hurt_threshhold_default = 2.7f;
        private float idle_threshhold = 2.4f;
        private float atk_threshhold = 3.46f;
        private float atk_interval = 0.94f;
        public bool sleep
        { get; set; } = true;
        private Rectangle wakeup_rectangle = new Rectangle(2400, 368, 32, 64);
        private bool wakeup_ready = false;
        private bool hit_while_down = false;

        // animation fields
        private float timer = 0f;
        private int frame_reset = 4;
        private bool left = false;
        private bool right = true;
        private bool flash = false;
        private float flash_timer = 0f;
        private bool teleporting = false;
        private bool teleport_flash = false;
        private float teleport_flash_timer = 0f;

        // attack fields
        private float atk_timer = 1.4f;
        private bool attacking = false;
        private float atk_counter = 0f;

        // kludge fields
        GameTime saved_gt;

        public Rectangle PositionRectangle
        { get { return new Rectangle((int)pos.X, (int)pos.Y, 32, 32); } }

        public Rectangle HitBox
        { get { return new Rectangle((int)pos.X + 11, (int)pos.Y + 8, 10, 18); } }

        public Lukas_Tutorial(Vector2 pos, Player player, TutorialLevel root)
        {
            this.pos = pos;
            this.player = player;
            this.root = root;
            pogoable = true;
            hurtful = false;

            loc_one = (int)pos.X + 20;
            loc_two = (int)pos.X - 100;

            y_one = (int)pos.Y;
            y_two = (int)pos.Y + 32;

            room = root.RealGetRoom(pos);
        }

        public override void LoadAssets(Texture2D sprite)
        {
            this.sprite = sprite;
        }

        public override void Update(GameTime gameTime)
        {
            saved_gt = gameTime;

            if (sleep)
                Sleep(gameTime);
            else
                ActualUpdate(gameTime);
        }

        public void ActualUpdate(GameTime gameTime)
        {
            if (!root.GetRoom(player.GetPos() + new Vector2(16, 16)).Intersects(HitBox) && !teleporting)
                return;

            root.GetBossHP(hp, max_hp);

            float elapsed_time = (float)gameTime.ElapsedGameTime.TotalSeconds;

            timer += elapsed_time;

            if (!hurt)
            {
                UpdateNormal(elapsed_time);
                AnimateNormal();
            }

            else
            {
                UpdateHurt(elapsed_time);
            }


            // animation stuff

            vsp = 0f;

            if (!teleporting)
            {
                frame.X = 32 * ((int)(timer * 10) % frame_reset);
                vsp = 0.1f * (float)Math.Sin(timer * 2) + 0.04f * Math.Sign(Math.Sin(timer * 2));
            }
                
            if (flash)
            {
                flash_timer += elapsed_time;
                if (flash_timer > 0.08f)
                    flash = false;
            }

            if (teleport_flash)
            {
                if (hurt)
                {
                    teleport_flash_timer = 0f;
                    teleport_flash = false;
                }
                else
                {
                    teleport_flash_timer += elapsed_time;
                    if (teleport_flash_timer > 0.08f)
                        teleport_flash = false;
                    frame.X = 256;
                }
            }

            float vsp_shift_down = 0f;

            if (hurt && hurt_timer < hurt_threshhold - 0.5f)
                vsp_shift_down = Math.Max(0, (y_two - pos.Y) / 10);

            pos.Y += vsp + vsp_shift_down;
            pos.X += hsp;


            // think this isn't needed????
            //for (int i = projectiles.Count - 1; i >= 0; i--)
            //    projectiles[i].Update(gameTime);
        }

        public void Sleep(GameTime gameTime)
        {
            if (player.HitBox.Intersects(wakeup_rectangle))
                wakeup_ready = true;
            
            else if (wakeup_ready && player.GetPos().X > wakeup_rectangle.X)
            {
                root.FightLukas(this, gameTime);
                wakeup_ready = false;
            }
            else if (wakeup_ready)
                wakeup_ready = false;

            float elapsed_time = (float)gameTime.ElapsedGameTime.TotalSeconds;

            timer += elapsed_time;

            frame.X = 32 * ((int)(timer * 10) % frame_reset);
            vsp = 0.1f * (float)Math.Sin(timer * 2) + 0.04f * Math.Sign(Math.Sin(timer * 2));

            pos.Y += vsp;
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            spriteBatch.Draw(sprite, PositionRectangle, frame, Color.White);

            if (flash && !teleporting)
                spriteBatch.Draw(sprite, PositionRectangle, new Rectangle(frame.X + 128, frame.Y, frame.Width, frame.Height), Color.White * 0.5f);

            if (flash && teleporting)
                spriteBatch.Draw(sprite, PositionRectangle, new Rectangle(frame.X, frame.Y + 32, frame.Width, frame.Height), Color.White * 0.5f);

            for (int i = projectiles.Count - 1; i >= 0; i--)
                projectiles[i].Draw(spriteBatch);
        }

        public override void DebugDraw(SpriteBatch spriteBatch, Texture2D blue)
        {
            spriteBatch.Draw(blue, HitBox, Color.Blue * 0.3f);
        }

        public override void Damage(float damage)
        {
            if (hurt && !hit_while_down)
            {
                hit_while_down = true;
                hurt_timer = 0f;
                hurt_threshhold = hurt_threshhold_default;
            }

            if (!hurt)
            {
                hurt = true;
                timer = 0f;
                hurt_threshhold = hurt_threshhold_default + 8f;
            }

            flash = true;
            flash_timer = 0f;

            hp -= damage;

            if (hp <= 0)
                Die();
        }

        // lukas-specific functions
        public void AddProjectile(float x, float y, string type, Rectangle room, bool dir)
        {
            var temp = new Lukas_Projectile(new Vector2(x, y), type, this, root, room, dir);
            temp.LoadAssets(sprite);
            projectiles.Add(temp);
            root.AddEnemy(temp);
        }

        public void RemoveProjectile(Lukas_Projectile proj)
        {
            projectiles.Remove(proj);
            root.RemoveEnemy(proj);
        }

        public override Vector2 GetPlayerPos()
        {
            return player.GetPos();
        }

        private void UpdateNormal(float elapsed_time)
        {
            atk_timer += elapsed_time;

            hit_while_down = false;

            if ((atk_timer > idle_threshhold && !attacking) || (atk_timer > atk_threshhold && attacking))
            {
                attacking = !attacking;
                atk_timer = 0;
                atk_counter = 0;
            }

            if (!attacking && atk_timer > idle_threshhold - 0.1f && !teleported)
                Teleport();

            if (attacking)
                Attack(0, atk_timer);
        }

        private void AnimateNormal()
        {
            right = Math.Abs(pos.X - loc_one) < Math.Abs(pos.X - loc_two);
            left = !right;


            if (attacking)
            {
                teleported = false;
                frame_reset = 6;
                frame.Y = 64;
            }

            else
            {
                frame_reset = 4;
                frame.Y = 0;
            }

            if (left)
                frame.Y += 32;

            Vector2 diff = GetPlayerPos() - pos + new Vector2(16, 8);

            if ((diff.X < 0 && left) || (diff.X > 0 && right))
                frame.Y += 160;
        }

        private void UpdateHurt(float elapsed_time)
        {
            hurt_timer += elapsed_time;
            frame.Y = 128;
            frame_reset = 4;

            // this function is kind of a mess
            // animation code and update code are mixed together here

            // -- teleporting: marker to check if currently doing teleport animation
            //                 not to be confused with teleportED which checks if Lukas already teleported in UpdateNormal
            //                 so he doesn't teleport every frame

            if (hurt_timer > hurt_threshhold - 1)
            {
                if (!teleporting)
                    timer = 0f;

                teleporting = true;
                frame.Y = 288;
                frame.X = 32 * ((int)(timer * 15) % 8);

                if (hurt_timer > hurt_threshhold - 0.5f && frame.X == 0)
                    TeleportOut();
            }

            if (hurt_timer > hurt_threshhold)
            {
                Teleport();
                hurt_timer = 0;
                hurt = false;
                teleported = true;
                atk_timer = 2.5f;
                attacking = false;
                teleporting = false;

                frame.Y = 0;
                frame.X = 0;

                right = Math.Abs(pos.X - loc_one) < Math.Abs(pos.X - loc_two);
                left = !right;

                if (left)
                    frame.Y += 32;
            }
        }

        public void UpdateDead(GameTime gameTime)
        {
            frame.Y = 128;
            frame_reset = 4;

            float elapsed_time = (float)gameTime.ElapsedGameTime.TotalSeconds;

            timer += elapsed_time;

            frame.X = 32 * ((int)(timer * 10) % frame_reset);

            vsp = 0.1f * (float)Math.Sin(timer * 2) + 0.04f * Math.Sign(Math.Sin(timer * 2));
            float vsp_shift_down = Math.Max(0, (y_two - pos.Y) / 10);

            pos.Y += vsp + vsp_shift_down;

            if (flash)
            {
                flash_timer += elapsed_time;
                if (flash_timer > 0.08f)
                    flash = false;
            }
        }

        private void Attack(int type, float timer)
        {
            if (type == 0)
            {
                // aimed attacks
                if (timer > atk_counter)
                {
                    int offset = 22;
                    if (left)
                        offset = 22 - 26;
                    AddProjectile(pos.X + offset, pos.Y - 0, "aim", room.bounds, left);
                    atk_counter += atk_interval;
                }
                    
            }
        }

        private void Teleport()
        {
            Random rnd = new Random();

            if (Math.Abs(pos.X - loc_one) < Math.Abs(pos.X - loc_two))
                pos.X = loc_two + rnd.Next(-16, 32);
            else
                pos.X = loc_one + rnd.Next(-32, 16); 
            teleported = true;

            // timer = 0f;
            pos.Y = y_one;

            teleport_flash = true;
        }

        private void TeleportOut()
        {
            pos.Y = y_one - 200;
        }

        private void Die()
        {
            for (int i = projectiles.Count() - 1; i >= 0; i--)
                RemoveProjectile(projectiles[i]);

            root.ResetBossHP();
            root.DefeatLukas(saved_gt, this);
        }


        // trivial functions
        public override Rectangle GetHitBox(Rectangle input)
        {
            return HitBox;
        }

        public override bool CheckCollision(Rectangle input)
        {
            return input.Intersects(HitBox);
        }
    }

    public class Lukas_Projectile : Enemy 
    {
        private Texture2D sprite;
        private string type;
        private Lukas_Tutorial boss;

        private Rectangle frame = new Rectangle(212, 80, 12, 12);
        private float speed = 2f;
        private Vector2 move;
        private Vector2 diff;
        private Rectangle room_bounds;

        private bool flash = true;
        private float flash_timer = 0f;

        private bool backwards = true;
        private bool dir;

        public Rectangle HitBox
        { get { return new Rectangle((int)pos.X, (int)pos.Y, 12, 12); } }

        public Lukas_Projectile(Vector2 pos, string type, Lukas_Tutorial boss, Level root, Rectangle room_bounds, bool dir) 
        {
            pogoable = false;
            destroy_projectile = false;

            this.pos = pos;
            this.type = type;
            this.root = root;
            this.boss = boss;
            this.room_bounds = room_bounds;
            this.dir = dir;

            Vector2 player_pos = boss.GetPlayerPos();

            if (type == "aim")
            {
                Vector2 initial_mov = new Vector2(-1, 1);
                if (dir)
                    initial_mov = new Vector2(1, 1);
                move = Vector2.Normalize(initial_mov) * speed * -1.1f;
            }

            if (type == "spew")
            {
                diff = player_pos - pos + new Vector2(-32, -32);
                diff.Normalize();

                move = diff * 5;
            }
                
                
        }

        public override void LoadAssets(Texture2D sprite)
        {
            this.sprite = sprite;
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            if (flash)
                spriteBatch.Draw(root.black, HitBox, Color.White);
            else
                spriteBatch.Draw(sprite, HitBox, frame, Color.White);
        }

        public override void Update(GameTime gameTime)
        {
            //var temp = root.SimpleCheckCollision(HitBox);

            //if (temp != null)
            if (!HitBox.Intersects(room_bounds))
                boss.RemoveProjectile(this);

            pos += move * 2;

            if (type == "aim" && move.Length() < 5)
            {
                if (move.Length() < 0.05f && backwards)
                {
                    backwards = false;
                    Vector2 player_pos = boss.GetPlayerPos();
                    diff = player_pos - pos + new Vector2(16, 16);
                    diff = Vector2.Normalize(diff);
                }
                    
                if (backwards)
                {
                    Vector2 initial_mov = new Vector2(-1, 1);
                    if (dir)
                        initial_mov = new Vector2(1, 1);
                    move += Vector2.Normalize(initial_mov) * 0.14f;
                }
                    

                else
                {
                    move += diff * 0.15f;
                }
                    
                    
            }

            if (flash)
            {
                flash_timer += (float)gameTime.ElapsedGameTime.TotalSeconds;
                if (flash_timer > 0.08f)
                    flash = false;
            }
        }

        // obligatory
        public override void DebugDraw(SpriteBatch spriteBatch, Texture2D blue)
        {
            spriteBatch.Draw(blue, HitBox, Color.Blue * 0.3f);
        }
        public override bool CheckCollision(Rectangle input)
        {
            return input.Intersects(HitBox);
        }
        public override Rectangle GetHitBox(Rectangle input)
        {
            return HitBox;
        }
    }

    // styx
    public class Kanna_Boss : Enemy
    {
        private float hp = 24;
        private int max_hp = 24;
        new private StyxLevel root;
        private Texture2D sprite;

        private bool flash = false;
        private float flash_timer = 0f;
        private float flash_limit = 0.1f;
        private int state = 1;
        private float state_timer = 0f;
        private bool state_change = false;
        private bool cooldown = false;
        private bool short_cooldown = false;
        private float cooldown_timer = 0f;
        private int num_states = 3;
        private Random rd = new Random();
        private int player_dir = 1;
        private float hspeed = 2.3f;
        private int jmp_dst = 108;
        private float vsp = 0f;
        private float grav = 0.12f;
        private float grav_max = 5f;
        private float jmp_vsp = -3.7f;
        private float air_time;
        private float atk_zero_duration = 0.3f;
        private bool shots_fired = false;
        private float walk_timer = 0f;

        private bool triggered = false;
        private bool trigger_watch = false;
        public bool mask = true;

        private Rectangle frame = new Rectangle(256, 64, 32, 32);

        private int h_oset = 11;
        private int v_oset = 14;

        private GameTime gt_copy;

        public Rectangle PositionRectangle
        { get { return new Rectangle((int)pos.X, (int)pos.Y, 32, 32); } }

        public Rectangle HitBox
        { get { return new Rectangle((int)pos.X + h_oset, (int)pos.Y + v_oset, 32 - (h_oset * 2), 32 - v_oset); } }

        public Kanna_Boss(Vector2 pos, Player player, StyxLevel root)
        {
            this.pos = pos;
            this.player = player;
            this.root = root;

            hurtful = false;

            // i have no idea how i came up with this LMAOOO
            air_time = jmp_vsp * jmp_vsp / grav;
        }



        public override void Update(GameTime gameTime)
        {
            gt_copy = gameTime;

            if (triggered && !root.prog_manager.GetFlag(FLAGS.kanna_defeated))
            {
                ActualUpdate(gameTime);

                return;
            }

            else if (!root.prog_manager.GetFlag(FLAGS.kanna_defeated))
            {
                if (player.HitBox.Intersects(root.kanna_trigger))
                    trigger_watch = true;

                else if (player.HitBox.Y > root.kanna_trigger.Y && trigger_watch)
                    root.FightKanna(this, gameTime);

                else
                    trigger_watch = false;
            }

            else
            {
                //HandleFlash(gameTime);
                pogoable = false;
            }
        }

        private void ActualUpdate(GameTime gameTime)
        {
            root.GetBossHP(hp, max_hp);

            if (cooldown)
                Cooldown(gameTime);

            else
                CycleAttacks(gameTime);

            HandleFlash(gameTime);
            
        }

        private void CycleAttacks(GameTime gameTime)
        {
            if (state_change)
            {

                // change the state, save the player_dir, do attack specific setup
                state_change = false;

                shots_fired = false;

                int next_state = rd.Next(num_states);

                while (next_state == state)
                    next_state = rd.Next(num_states);

                state = next_state;

                // player_dir
                player_dir = Math.Sign(player.HitBox.X + (player.HitBox.Width / 2) - (HitBox.X + (HitBox.Width / 2)));

                if (player_dir == 0)
                    player_dir = 1;


                // atk specific setup
                if (state == 2)
                {
                    vsp = jmp_vsp;
                    if (!root.kanna_zone.Contains(new Vector2(pos.X + (jmp_dst * player_dir) + 16, pos.Y + 16)))
                        player_dir *= -1;
                }

                if (state == 0)
                {
                    if (!root.kanna_zone.Contains(new Vector2(pos.X + (hspeed * atk_zero_duration * 60 * player_dir * -1) + 16, pos.Y + 16)))
                        player_dir *= -1;
                }

            }



            if (state == 0)
                AtkZero(gameTime);
            else if (state == 1)
                AtkOne(gameTime);
            else if (state == 2)
                AtkTwo(gameTime);
        }

        private void AtkZero(GameTime gameTime)
        {

            /****** walk around ******/

            float dist = hspeed * (float)gameTime.ElapsedGameTime.TotalSeconds * 60 * player_dir * -1;

            //if (!root.kanna_zone.Contains(new Vector2(pos.X + dist, pos.Y)))
            //{
            //    player_dir *= -1;
            //    dist *= -1;
            //}
                

            pos.X += dist;

            // animate
            frame.X = 288;
            frame.Y = 0;

            if (player_dir == -1)
                frame.Y = 64;


            // change state
            state_timer += (float)gameTime.ElapsedGameTime.TotalSeconds;

            if (state_timer > atk_zero_duration)
            {
                state_timer = 0f;
                state_change = true;
                cooldown = true;
                short_cooldown = true;
            }
        }

        private void AtkOne(GameTime gameTime)
        {
            /****** fire shots ******/

            frame.X = 320;
            frame.Y = 0;

            if (shots_fired)
                frame.X += 96;

            if (player_dir == -1)
                frame.Y = 64;

            state_timer += (float)gameTime.ElapsedGameTime.TotalSeconds;

            if (state_timer > 0.4f && !shots_fired)
            {
                shots_fired = true;
                var shot = new Kanna_Projectile(new Vector2(HitBox.X + (HitBox.Width/2), HitBox.Y + (HitBox.Height/2) - 2), 
                                                root, 
                                                sprite, 
                                                player_dir == 1, 
                                                false
                                                );
                root.AddEnemy(shot);

            }

            if (state_timer > 0.86f)
            {
                state_timer = 0f;
                state_change = true;
                cooldown = true;
            }
        }

        private void AtkTwo(GameTime gameTime)
        {
            /****** jump & shoot ******/

            vsp += grav;

            if (vsp > grav_max)
                vsp = grav_max;

            float vsp_col_check = vsp * (float)gameTime.ElapsedGameTime.TotalSeconds * 60;
            if (vsp_col_check > 0)
                vsp_col_check += 1;
            else
                vsp_col_check -= 1;

            Wall vcheck = root.SimpleCheckCollision(new Rectangle(HitBox.X, (int)(HitBox.Y + vsp_col_check), HitBox.Width, HitBox.Height));

            if (vcheck != null)
            {
                if (vsp < 0)
                    pos.Y = vcheck.bounds.Bottom - v_oset;
                else
                    pos.Y = vcheck.bounds.Top - PositionRectangle.Height;
                vsp = 0;

                // change state
                state_timer = 0f;
                state_change = true;
                cooldown = true;
            }

            pos.Y += vsp * (float)gameTime.ElapsedGameTime.TotalSeconds * 60;

            pos.X += jmp_dst / air_time * player_dir * (float)gameTime.ElapsedGameTime.TotalSeconds * 60;


            state_timer += (float)gameTime.ElapsedGameTime.TotalSeconds;

            if (state_timer > 0.4f && !shots_fired)
            {
                shots_fired = true;

                int shot_xoset = - 4;
                if (player_dir == -1)
                    shot_xoset = 10;

                var shot = new Kanna_Projectile(new Vector2(HitBox.X + (HitBox.Width / 2) - shot_xoset, HitBox.Y + (HitBox.Height / 2) - 1),
                                                root,
                                                sprite,
                                                player_dir == 1,
                                                true
                                                );
                root.AddEnemy(shot);

            }


            // animate

            frame.X = 384;
            frame.Y = 0;

            if (shots_fired)
                frame.X += 96;

            if (player_dir == -1)
                frame.Y = 64;
            
            
        }

        private void Cooldown(GameTime gameTime)
        {
            frame.X = 256;
            frame.Y = 0;

            if (player_dir == -1)
                frame.Y = 64;

            cooldown_timer += (float)gameTime.ElapsedGameTime.TotalSeconds;

            if (cooldown_timer > 0.57f || (cooldown_timer > 0.48f && short_cooldown))
            {
                cooldown_timer = 0f;
                cooldown = false;
            }
        }

        public void Trigger()
        {
            triggered = true;
            player_dir = Math.Sign(player.HitBox.X + (player.HitBox.Width / 2) - (HitBox.X + (HitBox.Width / 2)));
        }

        public void HandleFlash(GameTime gameTime)
        {
            if (flash)
            {
                flash_timer += (float)gameTime.ElapsedGameTime.TotalSeconds;

                if (flash_timer > flash_limit)
                {
                    flash = false;
                    flash_timer = 0f;
                }
            }
        }


        // for cutscene animation stuff
        public void DoPhysics(GameTime gameTime)
        {
            vsp += grav;

            if (vsp > grav_max)
                vsp = grav_max;

            float vsp_col_check = vsp * (float)gameTime.ElapsedGameTime.TotalSeconds * 60;
            if (vsp_col_check > 0)
                vsp_col_check += 1;
            else
                vsp_col_check -= 1;

            Wall vcheck = root.SimpleCheckCollision(new Rectangle(HitBox.X, (int)(HitBox.Y + vsp_col_check), HitBox.Width, HitBox.Height));

            if (vcheck != null)
            {
                if (vsp < 0)
                    pos.Y = vcheck.bounds.Bottom - v_oset;
                else
                    pos.Y = vcheck.bounds.Top - PositionRectangle.Height;
                vsp = 0;

                frame.X = 256;
                frame.Y = 0;

                player_dir = Math.Sign(player.HitBox.X + (player.HitBox.Width / 2) - (HitBox.X + (HitBox.Width / 2)));

                if (player_dir == -1)
                    frame.Y = 64;
            }

            pos.Y += vsp * (float)gameTime.ElapsedGameTime.TotalSeconds * 60;
        }

        public void DoWalk(GameTime gameTime)
        {
            pos.X += 1.6f * (float)gameTime.ElapsedGameTime.TotalSeconds * 60;

            frame.X = 256 + (32 * ((int)walk_timer % 8));
            frame.Y = 128;

            walk_timer += 14 * (float)gameTime.ElapsedGameTime.TotalSeconds;
        }
        // end cutscene animation stuff

        public override void Damage(float damage)
        {
            if (!root.prog_manager.GetFlag(FLAGS.kanna_defeated))
            {
                hp -= damage;
                flash = true;

                if (hp < 8)
                {
                    root.RemoveArrows();
                    root.ResetBossHP();
                    root.DefeatKanna(this, gt_copy);

                    flash = false;
                }
            }
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            int mask_oset = 0;

            if (!mask)
                mask_oset -= 256;

            Rectangle temp_frame = new Rectangle(frame.X + mask_oset, frame.Y, frame.Width, frame.Height);

            spriteBatch.Draw(sprite, PositionRectangle, temp_frame, Color.White);

            if (flash)
            {
                Rectangle flash_frame = new Rectangle(frame.X + mask_oset, frame.Y + 32, frame.Width, frame.Height);
                spriteBatch.Draw(sprite, PositionRectangle, flash_frame, Color.White * 0.5f);
            }
        }

        public override void DebugDraw(SpriteBatch spriteBatch, Texture2D blue)
        {
            spriteBatch.Draw(blue, HitBox, Color.Blue * 0.3f);

            
        }

        public override void LoadAssets(Texture2D sprite)
        {
            this.sprite = sprite;
        }

        public override Rectangle GetHitBox(Rectangle input)
        {
            return HitBox;
        }

        public override bool CheckCollision(Rectangle input)
        {
            return input.Intersects(HitBox);
        }
    }

    public class Kanna_Projectile : Enemy
    {
        private Texture2D img;

        private Rectangle frame_left = new Rectangle(64, 283, 13, 5);
        private Rectangle frame_right = new Rectangle(64, 267, 13, 5);
        private Rectangle frame_diag_left = new Rectangle(80, 264, 8, 8);
        private Rectangle frame_diag_right = new Rectangle(80, 280, 8, 8);

        private bool right;
        private bool diag;

        private float hspeed = 6f / 2;
        private float diagspeed = 5f / 2;

        private Rectangle bounds;


        public Rectangle HitBox
        { get { return new Rectangle((int)pos.X, (int)pos.Y, 3, 3); } }

        public Rectangle DrawBox_Left
        { get { return new Rectangle((int)pos.X - 1, (int)pos.Y - 1, 13, 5); } }

        public Rectangle DrawBox_Right
        { get { return new Rectangle((int)pos.X - 9, (int)pos.Y - 1, 13, 5); } }

        public Rectangle DrawBox_DiagLeft
        { get { return new Rectangle((int)pos.X, (int)pos.Y - 5, 8, 8); } }

        public Rectangle DrawBox_DiagRight
        { get { return new Rectangle((int)pos.X - 5, (int)pos.Y - 5, 8, 8); } }

        public Kanna_Projectile(Vector2 pos, StyxLevel root, Texture2D img, bool right, bool diag)
        {
            this.pos = pos;
            this.root = root;
            this.img = img;
            this.right = right;
            this.diag = diag;

            //hurtful = false;
            destroy_projectile = false;
            pogoable = false;

            bounds = root.RealGetRoom(pos).bounds;
        }

        public override void LoadAssets(Texture2D sprite)
        {
            // nothing lol
        }

        public override void Update(GameTime gameTime)
        {

            float frame_factor = (float)gameTime.ElapsedGameTime.TotalSeconds * 60;

            if (!diag && right)
                pos.X += hspeed * frame_factor;

            else if (!diag && !right)
                pos.X += hspeed * -1 * frame_factor;

            else if (diag && right)
            {
                pos.X += diagspeed * frame_factor;
                pos.Y += diagspeed * frame_factor;
            }

            else if (diag && !right)
            {
                pos.X += diagspeed * -1 * frame_factor;
                pos.Y += diagspeed * frame_factor;
            }

            Wall check = root.SimpleCheckCollision(HitBox);

            if (check != null)
            {
                int fx_xpos = check.bounds.Right - 8;
                int fx_ypos = HitBox.Y - 7;
                if (right && !diag)
                    fx_xpos = check.bounds.Left - 8;
                if (diag)
                {
                    fx_xpos = HitBox.X;
                    fx_ypos = check.bounds.Top - 8;
                }


                RangedFX particle = new RangedFX(new Vector2(fx_xpos, fx_ypos), root.particle_img, root, true);

                root.AddFX(particle);


                root.RemoveEnemy(this);
            }

            if (!bounds.Contains(pos))
                root.RemoveEnemy(this);
                
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            if (diag && right)
                spriteBatch.Draw(img, DrawBox_DiagRight, frame_diag_right, Color.White);

            else if (!diag && right)
                spriteBatch.Draw(img, DrawBox_Right, frame_right, Color.White);

            else if (!diag && !right)
                spriteBatch.Draw(img, DrawBox_Left, frame_left, Color.White);

            else if (diag && !right)
                spriteBatch.Draw(img, DrawBox_DiagLeft, frame_diag_left, Color.White);
        }

        public override void OnDamage()
        {
            int xoset = 0;
            if (!right)
                xoset = -8;

            RangedFX particle = new RangedFX(new Vector2(pos.X + xoset, pos.Y - 7), root.particle_img, root, true);
            root.AddFX(particle);
            root.RemoveEnemy(this);
        }

        public override void DebugDraw(SpriteBatch spriteBatch, Texture2D blue)
        {
            spriteBatch.Draw(blue, HitBox, Color.Blue * 0.3f);
        }

        public override Rectangle GetHitBox(Rectangle input)
        {
            return HitBox;
        }

        public override bool CheckCollision(Rectangle input)
        {
            return input.Intersects(HitBox);
        }
    }

    public class Mushroom_Boss : Enemy
    {
        private float hp = 11;
        private int max_hp = 11;
        new private StyxLevel root;
        private Texture2D sprite;
        private Random rnd;
        private Rectangle frame = new Rectangle(0, 128, 72, 72);

        private Mushroom_Hand right_hand;
        private Mushroom_Body body;

        private bool sleep = true;
        private bool trigger_watch = false;

        private float atk_timer = 0f;
        private float atk0_threshold = 6.5f;                // initial threshhold starts very large
        private float atk0_threshold_default = 3.5f;        // once player knows how to hit boss, lower it
        private float atk0_smash_threshold = 1f;
        private float atk1_threshold = 3f;
        private float atk1_stop_threshold = 1.5f;
        private float atk1_emerge_threshold = 1f;
        private int atk = 1;
        private int dir = 1;
        private bool state_change = false;
        private int move_dist = 72;
        private bool smashed = false;
        private int base_y = 0;
        private int ground_y = 0;
        private bool projectiled = false;
        private bool burrowed = false;
        private bool flash = false;
        private float flash_timer = 0.0f;
        private bool damaged;
        private bool shake = false;

        private int h_oset = 8;
        private int v_oset = 17;

        private int h_oset_top = 16;
        private int v_oset_top = 14;

        private Vector2[] angles =
        {
            new Vector2((float)Math.Cos(CONSTANTS.angle75), (float)Math.Sin(CONSTANTS.angle75) * -1),
            new Vector2((float)Math.Cos(CONSTANTS.angle45), (float)Math.Sin(CONSTANTS.angle45) * -1),
            new Vector2((float)Math.Cos(CONSTANTS.angle60), (float)Math.Sin(CONSTANTS.angle60) * -1),
            new Vector2((float)Math.Cos(CONSTANTS.angle60) * -1, (float)Math.Sin(CONSTANTS.angle60) * -1),
            new Vector2((float)Math.Cos(CONSTANTS.angle45) * -1, (float)Math.Sin(CONSTANTS.angle45) * -1),
            new Vector2((float)Math.Cos(CONSTANTS.angle75) * -1, (float)Math.Sin(CONSTANTS.angle75) * -1),
        };

        public Rectangle PositionRectangle
        { get { return new Rectangle((int)pos.X, (int)pos.Y, 72, 72); } }

        public Rectangle HitBox
        { get { return new Rectangle((int)pos.X + h_oset, (int)pos.Y + v_oset, 72 - (h_oset * 2), 7); } }

        public Rectangle HitBoxTop
        { get { return new Rectangle((int)pos.X + h_oset_top, (int)pos.Y + v_oset_top, 72 - (h_oset_top * 2), 3); } }

        public Mushroom_Boss(Vector2 pos, Player player, StyxLevel root)
        {
            this.pos = pos;
            this.player = player;
            this.root = root;

            hurtful = true;
            super_pogo = true;

            right_hand = new Mushroom_Hand(new Vector2(pos.X + 72, pos.Y + 40), player, root);
            body = new Mushroom_Body(new Vector2(pos.X, pos.Y), player, root);
            root.AddEnemy(right_hand);
            root.AddEnemy(body);

            base_y = (int)pos.Y;
            ground_y = (int)pos.Y + 58;

            rnd = new();


            // set up for first attack
            atk_timer = atk1_threshold - atk1_stop_threshold;
            this.pos.Y = ground_y;

            right_hand.SetPosX(this.pos.X + 20);
            right_hand.SetPosY(this.pos.Y + 40);
        }


        public override void LoadAssets(Texture2D sprite)
        {
            this.sprite = sprite;

            room = root.RealGetRoom(pos);
        }

        public override void Update(GameTime gameTime)
        {
            body.SetPosX(pos.X + 0);
            body.SetPosY(pos.Y + 8);

            if (room != null)
                if (!player.HitBox.Intersects(room.bounds))
                    return;

            if (flash)
            {
                flash_timer += (float)gameTime.ElapsedGameTime.TotalSeconds;

                if (flash_timer > CONSTANTS.flash_limit)
                {
                    flash = false;
                    flash_timer = 0f;
                }
            }


            if (sleep)
            {
                Sleep(gameTime);
                return;
            }


            // *** not asleep, boss fight time!!! ***

            if (state_change)
            {
                state_change = false;
                smashed = false;
                projectiled = false;
                atk_timer = 0f;

                CalculateDir();


                if (atk == 1)
                    atk = 0;
                else
                    atk = 1;


                if (atk == 1 && !root.mushroom_zone.Contains(new Rectangle(HitBox.X + (dir * move_dist),
                                                                           HitBox.Y, HitBox.Width, HitBox.Height)))
                {
                    dir *= -1;
                }
            }

            root.GetBossHP(hp, max_hp);

            atk_timer += (float)gameTime.ElapsedGameTime.TotalSeconds;

            if (atk == 0)
                AtkZero(gameTime);
            if (atk == 1)
                AtkOne(gameTime);
        }

        private void CalculateDir()
        {
            if ((int)player.GetPos().X < (int)pos.X + 18)
                dir = -1;
            else if ((int)player.GetPos().X > (int)pos.X + 18)
                dir = 1;
            else
                dir = 0;
        }

        private void AtkZero(GameTime gameTime)
        {
            // SMASH !!!

            if (atk_timer > atk0_threshold)
            {
                state_change = true;
            }

            if (atk_timer > atk0_smash_threshold && !smashed)
            {
                smashed = true;

                right_hand.SetPosY(pos.Y + 40);

                int x_oset = -4;
                if (dir == -1)
                    x_oset = (right_hand.HitBox.Width / 2) + 4;

                var shock = new Shockwave(
                    new Vector2(right_hand.HitBox.X + x_oset, right_hand.HitBox.Y + right_hand.HitBox.Height - 10),
                    root,
                    sprite,
                    new Rectangle(128, 112, 6, 16),
                    dir == 1
                    );

                root.AddEnemy(shock);
            }

            if (dir == -1)
                right_hand.SmoothSetPosX(pos.X - 32, gameTime, 3);
            else
                right_hand.SmoothSetPosX(pos.X + 72, gameTime, 3);

            pos.Y = base_y;


            if (smashed)
                right_hand.SetPosY(pos.Y + 40);
            else
                right_hand.SetPosY(pos.Y);


            // animate

            if (dir == -1 && !damaged)
                frame.X = 72;
            else if (!damaged)
                frame.X = 0;
            else
                frame.X = 72 * 3;
        }

        private void AtkOne(GameTime gameTime)
        {
            // reposition

            if (atk_timer > atk1_threshold)
            {
                state_change = true;
            }

            float frame_factor = 60 * (float)gameTime.ElapsedGameTime.TotalSeconds;

            // change boss properties
            if (atk_timer < atk1_threshold - atk1_emerge_threshold)
            {
                burrowed = true;
                pogoable = false;
                hurtful = false;
                damaged = false;
            }
            else
            {
                burrowed = false;
                pogoable = true;
                hurtful = true;
            }



            if (atk_timer < atk1_threshold - atk1_stop_threshold && pos.Y != ground_y)
            {
                // go under ground

                pos.Y += Math.Abs(pos.Y - ground_y) / (5 / frame_factor);

                if (Math.Abs(pos.Y - ground_y) < 2)
                    pos.Y = ground_y;
            }

            if (atk_timer < atk1_threshold - atk1_stop_threshold && pos.Y == ground_y)
            {
                pos.X += (player.GetPos().X - 22 - pos.X) / (5 / frame_factor);
            }

            else if (atk_timer > atk1_threshold - atk1_emerge_threshold && pos.Y != base_y)
            {
                // pop up out of ground

                pos.Y -= Math.Abs(pos.Y - base_y) / (5 / frame_factor);

                if (Math.Abs(pos.Y - base_y) < 2)
                    pos.Y = base_y;

                if (!projectiled)
                {
                    foreach (Vector2 angle in angles)
                    {
                        float fudge_factor = (0.5f - (float)rnd.NextDouble()) / 6f;

                        int rock_index = rnd.Next(0, 4);

                        var proj = new ArcProjectile(
                                new Vector2(pos.X + (72 / 2), root.mushroom_zone.Bottom),
                                new Vector2((angle.X / 1.5f) + fudge_factor, angle.Y) * 4f,
                                root,
                                sprite,
                                new Rectangle(-1, -1, 10, 10),
                                new Rectangle(128 + (16 * rock_index), 96, 10, 10),
                                0.08f
                            );

                        root.AddEnemy(proj);
                    }

                    projectiled = true;
                }

            }


            // animate
            if (atk_timer > atk1_threshold - atk1_emerge_threshold)
                frame.X = 72 * 2;

            shake = atk_timer > atk1_threshold - atk1_stop_threshold && atk_timer < atk1_threshold - atk1_emerge_threshold;


            right_hand.SetPosX(pos.X + 20);
            right_hand.SetPosY(pos.Y + 40);
        }

        public void Sleep(GameTime gameTime)
        {
            if (player.HitBox.Intersects(root.mushroom_trigger))
                trigger_watch = true;

            else if (player.HitBox.X < root.mushroom_trigger.X && trigger_watch)
            {
                sleep = false;
                root.FightMushroom(gameTime);
            }
                
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            right_hand.Draw(spriteBatch);

            Rectangle draw_rectangle = PositionRectangle;

            if (shake)
                draw_rectangle.X = PositionRectangle.X + (int)((rnd.Next(0, 2) - 0.5f) * 2);
            else
                draw_rectangle.X = PositionRectangle.X;


            spriteBatch.Draw(sprite, draw_rectangle, frame, Color.White);

            if (flash)
            {
                Rectangle flash_frame = new Rectangle(frame.X, frame.Y + 72, 72, 72);
                spriteBatch.Draw(sprite, draw_rectangle, flash_frame, Color.White * 0.4f);
            }
        }

        public override void Damage(float damage)
        {
            if (burrowed)
                return;


            //float fudge_factor = (0.5f - (float)rnd.NextDouble());
            //root.audio_manager.PlaySound("tick", fudge_factor);

            flash = true;

            if (player.GetPos().Y > HitBox.Y)
                return;

            hp -= damage;

            if (atk0_threshold > atk0_threshold_default && atk == 0)
            {
                atk0_threshold = atk0_threshold_default;
                atk_timer = 2f;
            }
            

            

            damaged = true;

            int particle_oset = rnd.Next(0, 5);

            if (hp <= 0)
                Die();
        }

        private void Die()
        {
            root.RemoveEnemy(body);
            root.RemoveEnemy(right_hand);
            root.RemoveEnemy(this);
            root.ResetBossHP();

            root.DefeatMushroom();
        }

        public override void DebugDraw(SpriteBatch spriteBatch, Texture2D blue)
        {
            spriteBatch.Draw(blue, HitBox, Color.Blue * 0.3f);
            spriteBatch.Draw(blue, HitBoxTop, Color.Blue * 0.3f);
            //spriteBatch.Draw(blue, PositionRectangle, Color.Blue * 0.3f);
        }


        public override bool CheckCollision(Rectangle input)
        {
            return input.Intersects(HitBox) || input.Intersects(HitBoxTop);
        }

        public override Rectangle GetHitBox(Rectangle input)
        {
            if (input.Intersects(HitBoxTop))
                return HitBoxTop;

            return HitBox;
        }
    }

    public class Mushroom_Body : Enemy
    {
        new private StyxLevel root;
        private Texture2D sprite;

        private int h_oset = 20;
        private int v_oset = 16;

        public Rectangle PositionRectangle
        { get { return new Rectangle((int)pos.X, (int)pos.Y, 72, 72); } }

        public Rectangle HitBox
        { get { return new Rectangle((int)pos.X + h_oset, (int)pos.Y + v_oset, 72 - (h_oset * 2), 64 - v_oset); } }

        public Mushroom_Body(Vector2 pos, Player player, StyxLevel root)
        {
            this.pos = pos;
            this.player = player;
            this.root = root;

            hurtful = true;
            super_pogo = false;
        }


        public override void LoadAssets(Texture2D sprite)
        {
            this.sprite = sprite;
        }

        public override void Update(GameTime gameTime)
        {
            // throw new NotImplementedException();
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            // throw new NotImplementedException();
        }

        public void SetPosX(float x)
        {
            pos.X = x;
        }

        public void SetPosY(float y)
        {
            pos.Y = y;
        }




        public override void DebugDraw(SpriteBatch spriteBatch, Texture2D blue)
        {
            spriteBatch.Draw(blue, HitBox, Color.Blue * 0.3f);
            //spriteBatch.Draw(blue, PositionRectangle, Color.Blue * 0.3f);
        }


        public override bool CheckCollision(Rectangle input)
        {
            return input.Intersects(HitBox);
        }

        public override Rectangle GetHitBox(Rectangle input)
        {
            return HitBox;
        }


    }

    public class Mushroom_Hand : Enemy
    {
        new private StyxLevel root;
        private Texture2D sprite;

        private int h_oset = 5;
        private int v_oset = 3;

        private bool flash = false;
        private float flash_timer = 0f;

        private Random rnd;

        private Rectangle frame = new Rectangle(192, 0, 32, 32);

        public Rectangle PositionRectangle
        { get { return new Rectangle((int)pos.X, (int)pos.Y, 32, 32); } }

        public Rectangle HitBox
        { get { return new Rectangle((int)pos.X + h_oset, (int)pos.Y + v_oset, 32 - (h_oset * 2), 32 - v_oset); } }

        public Mushroom_Hand(Vector2 pos, Player player, StyxLevel root)
        {
            this.pos = pos;
            this.player = player;
            this.root = root;

            hurtful = true;
            super_pogo = true;

            rnd = new Random();
        }


        public override void LoadAssets(Texture2D sprite)
        {
            this.sprite = sprite;
        }

        public override void Update(GameTime gameTime)
        {
            if (flash)
            {
                flash_timer += (float)gameTime.ElapsedGameTime.TotalSeconds;

                if (flash_timer > CONSTANTS.flash_limit)
                {
                    flash_timer = 0;
                    flash = false;
                }
            }
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            spriteBatch.Draw(sprite, PositionRectangle, frame, Color.White);

            if (flash)
            {
                Rectangle flash_frame = new Rectangle(frame.X, frame.Y + frame.Height, frame.Width, frame.Height);

                spriteBatch.Draw(sprite, PositionRectangle, flash_frame, Color.White * 0.4f);
            }
        }

        public void SetPosX(float x)
        {
            pos.X = x;
        }

        public void SetPosY(float y)
        {
            pos.Y = y;
        }

        public void SmoothSetPos(Vector2 new_pos, GameTime gameTime, float speed=5f)
        {
            float frame_factor = 60 * (float)gameTime.ElapsedGameTime.TotalSeconds;

            pos += (new_pos - pos) / (speed / frame_factor);

            if (Math.Abs(pos.X - new_pos.X) < 2)
                pos.X = new_pos.X;

            if (Math.Abs(pos.Y - new_pos.Y) < 2)
                pos.Y = new_pos.Y;
        }

        public void SmoothSetPosY(float y, GameTime gameTime, float speed = 5f)
        {
            float frame_factor = 60 * (float)gameTime.ElapsedGameTime.TotalSeconds;

            pos.Y += (y - pos.Y) / (speed / frame_factor);

            if (Math.Abs(pos.Y - y) < 2)
                pos.Y = y;
        }

        public void SmoothSetPosX(float x, GameTime gameTime, float speed = 5f)
        {
            float frame_factor = 60 * (float)gameTime.ElapsedGameTime.TotalSeconds;

            pos.X += (x - pos.X) / (speed / frame_factor);

            if (Math.Abs(pos.X - x) < 2)
                pos.X = x;
        }


        public override void Damage(float damage)
        {
            flash = true;
        }



        public override void DebugDraw(SpriteBatch spriteBatch, Texture2D blue)
        {
            spriteBatch.Draw(blue, HitBox, Color.Blue * 0.3f);
        }

        public override bool CheckCollision(Rectangle input)
        {
            return input.Intersects(HitBox);
        }

        public override Rectangle GetHitBox(Rectangle input)
        {
            return HitBox;
        }


    }

    public class Famine : Enemy
    {
        protected new StyxLevel root;

        private Texture2D sprite;

        private GameTime saved_gt;

        private int h_oset = 16;
        private int v_oset = 40;

        private int num_heads = 3;
        private Famine_Head[] heads = new Famine_Head[3];
        private float[] head_timer = new float[3];
        private bool[] head_attacking = { false, false, false };
        private Vector2[] head_target = new Vector2[3];

        private float timer = 0f;
        private float flash_timer = 0f;

        private float dead_flash_timer = 0f;
        private float dead_flash_threshhold = 1.8f;
        private float flash_interval = 1.2f;

        private float atk_threshold = 6f;
        public float idle_threshold = 2f;

        private float target_fudge = 8f;

        private float hp;
        private int hp_max = 24;

        private int shooter_head = 2;
        private int slowest_head = 0;

        private bool flash = false;
        private bool dead = false;

        private Rectangle body_frame = new Rectangle(0, 128, 112, 240);
        private int num_body_frames = 3;
        private Vector2 neck_oset = new Vector2(56, 56);

        private Random rd = new Random();

        public Rectangle PositionRectangle
        { get { return new Rectangle((int)pos.X - 16, (int)pos.Y - 32, 112, 256 + 16); } }

        public Rectangle HitBox
        { get { return new Rectangle((int)pos.X + h_oset, (int)pos.Y + v_oset, PositionRectangle.Width - (h_oset * 2), PositionRectangle.Height - v_oset); } }

        public Famine(Vector2 pos, Player player, StyxLevel root)
        {
            this.pos = pos;
            this.player = player;
            this.root = root;

            room = root.RealGetRoom(pos);

            float one_mult = 0.33f;
            float two_mult = 0.66f;

            if (root.prog_manager.GetFlag(FLAGS.charons_blessing))
            {
                atk_threshold *= 0.42f;
                idle_threshold *= 0.82f;

                one_mult = 0.46f;
                two_mult = 0.92f;
            }
                

            List<float> timer_vals = new List<float>{ 0, 
                                                      atk_threshold * one_mult, 
                                                      atk_threshold * two_mult };
            float[] timer_init = { 0 , 0 , 0 };

            // randomize head atk timers

            int idex = rd.Next(3);
            timer_init[0] = timer_vals[idex];
            timer_vals.Remove(timer_vals[idex]);

            idex = rd.Next(2);
            timer_init[1] = timer_vals[idex];
            timer_vals.Remove(timer_vals[idex]);

            timer_init[2] = timer_vals[0];

            for (int i = 0; i < num_heads; i++)
            {
                // head init pos staggered
                Vector2 oset = new Vector2(((i % 2) * 8) + (i / 2) * -12, i * 40);
                Vector2 neck_oset_tmp = new Vector2(neck_oset.X, neck_oset.Y + (8 * i)); 
                heads[i] = new Famine_Head(pos + oset, neck_oset_tmp, player, root, this);
                root.AddEnemy(heads[i]);

                if (i == 0)
                    heads[i].highest = true;

                head_timer[i] = timer_init[i];

                // pull out index of slowest head
                if (timer_init[i] == 0)
                    slowest_head = i;
            }

            hp = hp_max;
        }

        public override void LoadAssets(Texture2D sprite)
        {
            this.sprite = sprite;

            for (int i = 0; i < num_heads; i++)
                heads[i].LoadAssets(sprite);
        }

        public override void Update(GameTime gameTime)
        {
            saved_gt = gameTime;

            if (!root.prog_manager.GetFlag(FLAGS.famine_started))
                return;

            root.GetBossHP(hp, hp_max);

            Room r = root.RealGetRoom(pos);

            if (!r.bounds.Intersects(player.HitBox))
                return;

            timer += (float)gameTime.ElapsedGameTime.TotalSeconds * 60 / CONSTANTS.frame_rate;

            for (int i = 0; i < num_heads; i++)
                UpdateHead(gameTime, heads[i], i, i==slowest_head);

            HandleFlash(gameTime);
        }

        protected void HandleFlash(GameTime gameTime)
        {
            if (flash)
            {
                flash_timer += (float)gameTime.ElapsedGameTime.TotalSeconds * 60 / CONSTANTS.frame_rate;
                if (flash_timer > CONSTANTS.flash_limit)
                {
                    flash_timer = 0;
                    flash = false;
                }
            }
        }

        public void UpdateHead(GameTime gameTime, Famine_Head head, int i, bool slowest)
        {
            head.Update(gameTime);

            if (dead)
                return;

            head_timer[i] += (float)gameTime.ElapsedGameTime.TotalSeconds;

            if (head_attacking[i])
            {
                if (i == shooter_head && i != 2)
                {
                    head.Shoot(gameTime, new Vector2(-24, -24));
                }
                else
                {
                    head.Attack(gameTime, head_target[i]);
                }
            }
            else
            {
                head.Idle(gameTime);
            }

            if (!head_attacking[i] && head_timer[i] > atk_threshold)
            {
                head_attacking[i] = true;
                head_target[i] = player.GetPos() + new Vector2(16, 16) + (head.calc_diff() / target_fudge);

                // cap to prevent cheese?
                // actually just makes cheese easier nvm
                //head_target[i].Y = Math.Max(head_target[i].Y, target_max_y);
                head_timer[i] = 0f;
            }

            if (head_attacking[i] && head_timer[i] > idle_threshold)
            {
                head_attacking[i] = false;
                head_timer[i] = 0f;

                if (i == slowest_head)
                {
                    shooter_head++;
                    if (shooter_head == 3)
                        shooter_head = 0;
                }
            }
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            Rectangle drawbox = PositionRectangle;

            if (!root.prog_manager.GetFlag(FLAGS.famine_started))
                drawbox.Y += (int)root.famine_draw_oset;

            Rectangle body_frame_tmp = body_frame;
            body_frame_tmp.X += body_frame.Width * (int)(timer * 10 % num_body_frames);

            for (int i = 0; i < num_heads; i++)
            {
                heads[i].timer = timer;
                heads[i].Draw(spriteBatch);
            }

            spriteBatch.Draw(sprite, drawbox, body_frame_tmp, Color.Black);

            if (flash)
                spriteBatch.Draw(sprite, drawbox, body_frame_tmp, Color.White * 0.03f);
                
        }

        public void Animate(GameTime gameTime, bool yell, bool flashing=false)
        {
            timer += (float)gameTime.ElapsedGameTime.TotalSeconds * 60 / CONSTANTS.frame_rate;

            if (flashing)
            {
                dead_flash_timer += (float)gameTime.ElapsedGameTime.TotalSeconds * 60 / CONSTANTS.frame_rate;

                if (dead_flash_timer > dead_flash_threshhold)
                {
                    flash = true;
                    for (int i = 0; i < num_heads; i++)
                        heads[i].flash = true;

                    dead_flash_threshhold += flash_interval;
                    flash_interval /= 1.3f;
                }
            }

            for (int i = 0; i < num_heads; i++)
            {
                if (yell)
                    heads[i].Yell(gameTime, new Vector2(-24, -24));
                else
                    heads[i].Idle(gameTime);

                heads[i].HandleFlash(gameTime);
            }

            HandleFlash(gameTime);

        }

        public void ResetForFight()
        {
            timer = 0f;
        }


        public override bool CheckCollision(Rectangle input)
        {
            return input.Intersects(HitBox);
        }

        public override void DebugDraw(SpriteBatch spriteBatch, Texture2D blue)
        {
            spriteBatch.Draw(blue, HitBox, Color.Blue * 0.3f);
        }

        public override Rectangle GetHitBox(Rectangle input)
        {
            return HitBox;
        }

        public override void Damage(float damage)
        {
            hp -= damage;
            flash = true;

            if (hp <= 0)
                Die(saved_gt);
        }

        private void Die(GameTime gameTime)
        {
            if (!dead)
                root.ClearProjectiles();

            //hurtful = false;
            dead = true;

            for (int i = 0; i < num_heads; i++)
                heads[i].SetHurtful(false);

            root.GetBossHP(0, 0);
            root.DefeatFamine(gameTime, this);

            //root.RemoveEnemy(this);
        }

        public void RemoveSelf()
        {
            for (int i = 0; i < num_heads; i++)
                root.RemoveEnemy(heads[i]);

            root.RemoveEnemy(this);
        }


    }

    public class Famine_Head : Enemy
    {
        protected new StyxLevel root;

        private Texture2D sprite;
        private Famine famine;

        private int h_oset = 6;
        private int v_oset = 18;
        private float vsp = 0f;
        private float hsp = 0f;
        private float neck_vsp = 0f;
        private float neck_hsp = 0f;
        private bool extended = false;
        private bool fired = false;
        public bool highest = false;
        public bool flash = false;
        private bool draw_blue = false;
        private bool windup_flag = false;

        private float idle_timer = 0f;
        private float atk_timer = 0f;
        private float flash_timer = 0f;

        private Queue<Vector2> blue_queue = new Queue<Vector2>();
        int blue_queue_max = 0;

        private Rectangle frame = new Rectangle(0, 0, 32, 32);
        private Rectangle neck_frame = new Rectangle(256, 0, 16, 16);
        private int flash_xoset = 336;
        private int blue_xoset = 464;

        private Vector2 base_pos;
        private Vector2 windup;
        private Vector2 neck_oset;
        private int num_neck_frames = 5;
        private int neck_num = 7;
        private int num_head_frames = 4;
        private int sheet_orange_oset = 368;

        // this one is public
        public float timer = 0f;

        public Rectangle PositionRectangle
        { get { return new Rectangle((int)pos.X - h_oset, (int)pos.Y - (v_oset / 2), 32, 32); } }

        public Rectangle HitBox
        { get { return new Rectangle((int)pos.X, (int)pos.Y, PositionRectangle.Width - (h_oset * 2), PositionRectangle.Height - v_oset); } }

        public Famine_Head(Vector2 pos, Vector2 neck_oset, Player player, StyxLevel root, Famine famine)
        {
            this.pos = pos;
            this.player = player;
            this.root = root;
            this.famine = famine;
            this.neck_oset = neck_oset;

            base_pos = pos;
        }

        public override void LoadAssets(Texture2D sprite)
        {
            this.sprite = sprite;
        }

        public override void Update(GameTime gameTime)
        {
            HandleFlash(gameTime);
        }

        public void HandleFlash(GameTime gameTime)
        {
            if (flash)
            {
                flash_timer += (float)gameTime.ElapsedGameTime.TotalSeconds * 60 / CONSTANTS.frame_rate;
                if (flash_timer > CONSTANTS.flash_limit)
                {
                    flash_timer = 0;
                    flash = false;
                }
            }
        }

        public override void Damage(float damage)
        {
            famine.Damage(damage);
            flash = true;
        }

        public void Idle(GameTime gameTime)
        {
            atk_timer = 0;

            if ((pos - base_pos).Length() > 32)
                frame.Y = 96;
            else
                frame.Y = 0;

            // retract
            if (extended && pos != base_pos)
            {
                SmoothMove(gameTime, base_pos, 20);

                idle_timer = 0f;

                if ((pos - base_pos).Length() < 16)
                {
                    hurtful = true;
                }

                return;
            }

            extended = false;
            fired = false;
            hurtful = true;

            // circle spin
            idle_timer += (float)gameTime.ElapsedGameTime.TotalSeconds;

            hsp = 0.1f * (float)Math.Cos(idle_timer * 2) + 0.04f * Math.Sign(Math.Cos(idle_timer * 2));
            vsp = 0.1f * (float)Math.Sin(idle_timer * 2) + 0.04f * Math.Sign(Math.Sin(idle_timer * 2));

            pos.X += hsp;
            pos.Y += vsp;

            neck_hsp = 5f * (float)Math.Cos(idle_timer * 2) + 0.04f * Math.Sign(Math.Cos(idle_timer * 2));
            neck_vsp = 14f * (float)Math.Sin(idle_timer * 2) + 0.04f * Math.Sign(Math.Sin(idle_timer * 2));
        }

        public void Attack(GameTime gameTime, Vector2 target)
        {
            if (atk_timer == 0)
            {
                windup = target - pos;
                windup.Normalize();
                windup *= -16;
                windup += pos;
            }

            atk_timer += (float)gameTime.ElapsedGameTime.TotalSeconds;

            extended = true;

            if (atk_timer < famine.idle_threshold * 0.1f)
            {
                SmoothMove(gameTime, windup, 17);
                frame.Y = 96;

                windup_flag = true;
            }
                
            else
            {
                SmoothMove(gameTime, target, 15);
                //hurtful = pos != target;

                //hurtful = false;

                frame.Y = 32;

                hurtful = true;

                if ((pos - target).Length() < 16)
                {
                    frame.Y = 64;
                    //blue_queue.Clear();
                    blue_queue_max = 0;

                    hurtful = false;
                }
                else
                {
                    blue_queue_max = 7;
                }

                if (windup_flag && root.prog_manager.GetFlag(FLAGS.charons_blessing))
                {
                    Vector2 tmp_tgt = player.GetPos();
                    tmp_tgt.Y -= 80;
                    AddProjectile(pos, "spew", tmp_tgt, famine.room.bounds, false);
                    tmp_tgt.Y += 96 * 2;
                    AddProjectile(pos, "spew", tmp_tgt, famine.room.bounds, false);
                }
                windup_flag = false;
            }
                
        }

        public void Shoot(GameTime gameTime, Vector2 oset)
        {
            extended = true;

            SmoothMove(gameTime, base_pos + oset, 17);

            atk_timer += (float)gameTime.ElapsedGameTime.TotalSeconds;

            frame.Y = 32;

            float threshhold = 0.5f;
            if (root.prog_manager.GetFlag(FLAGS.charons_blessing))
                threshhold = 0.34f;

            if (atk_timer > threshhold * famine.idle_threshold && !fired)
            {
                fired = true;
                atk_timer = 0f;
                AddProjectile(pos, "spew", player.GetPos(), famine.room.bounds, false);

                if (root.prog_manager.GetFlag(FLAGS.charons_blessing))
                {
                    Vector2 tmp_tgt = player.GetPos();
                    tmp_tgt.Y -= 64;
                    AddProjectile(pos, "spew", tmp_tgt, famine.room.bounds, false);
                    tmp_tgt.Y += 80 * 2;
                    AddProjectile(pos, "spew", tmp_tgt, famine.room.bounds, false);
                }
            }
            else if (atk_timer > 0.1f * famine.idle_threshold && fired)
            {
                fired = false;
                atk_timer = -99f;
                AddProjectile(pos, "spew", player.GetPos(), famine.room.bounds, false);

                if (root.prog_manager.GetFlag(FLAGS.charons_blessing))
                {
                    Vector2 tmp_tgt = player.GetPos();
                    tmp_tgt.Y -= 64;
                    AddProjectile(pos, "spew", tmp_tgt, famine.room.bounds, false);
                    tmp_tgt.Y += 80 * 2;
                    AddProjectile(pos, "spew", tmp_tgt, famine.room.bounds, false);
                }
            }
        }

        public void Yell(GameTime gameTime, Vector2 oset)
        {
            blue_queue_max = 0;

            if (atk_timer == 0)
            {
                windup = base_pos + oset;
                windup.Normalize();
                windup *= -16;
                windup += pos;
            }

            atk_timer += (float)gameTime.ElapsedGameTime.TotalSeconds;

            extended = true;

            if (atk_timer < famine.idle_threshold * 0.1f)
            {
                SmoothMove(gameTime, windup, 17);
                frame.Y = 96;
            }

            else
            {
                SmoothMove(gameTime, base_pos + oset, 17);

                frame.Y = 32;
            }
        }

        public void AddProjectile(Vector2 pos, string type, Vector2 target, Rectangle room, bool dir)
        {
            Rectangle frame = new Rectangle(240, 0, 16, 16);

            if (root.prog_manager.GetFlag(FLAGS.charons_blessing))
                frame.Y += sheet_orange_oset;

            var temp = new Projectile(pos, type, target, this, root, room, dir, frame);
            temp.LoadAssets(sprite);
            root.AddEnemy(temp);
        }

        public Vector2 calc_diff()
        {
            return player.GetPos() - pos;
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            Rectangle drawbox = PositionRectangle;

            if (!root.prog_manager.GetFlag(FLAGS.famine_started))
                drawbox.Y += (int)root.famine_draw_oset;

            // draw spectral blue VFX when attacking
            if (blue_queue.Count > blue_queue_max)
                blue_queue.Dequeue();

            for (int i = 0; i < blue_queue.Count; i++)
            {
                Rectangle d_pos = new Rectangle((int)blue_queue.ToArray()[i].X - h_oset, 
                                                (int)blue_queue.ToArray()[i].Y - (v_oset / 2), 
                                                PositionRectangle.Width, 
                                                PositionRectangle.Height);

                Rectangle head_blue_frame = frame;
                head_blue_frame.X += blue_xoset;
                head_blue_frame.X += frame.Width * (int)(timer * 10 % num_head_frames);

                if (root.prog_manager.GetFlag(FLAGS.charons_blessing))
                    head_blue_frame.Y += sheet_orange_oset;

                spriteBatch.Draw(sprite, d_pos, head_blue_frame, Color.White * 0.06f);
            }

            if (blue_queue_max != 0)
                blue_queue.Enqueue(pos);


            // draw neck
            for (int i = 1; i < neck_num; i++)
            {
                float neck_hsp_tmp = neck_hsp / (neck_num - i);
                float neck_vsp_tmp = neck_vsp / (neck_num - i);

                if (extended)
                {
                    neck_hsp_tmp = 0f;
                    neck_vsp_tmp = 0f;
                }

                if (highest)
                    neck_vsp_tmp /= 2;

                Vector2 neck_base = base_pos + neck_oset;
                Vector2 neck_pos = (neck_base - pos) * i / neck_num;
                Rectangle neck_rect = new Rectangle(
                    (int)(pos.X + neck_pos.X + 8 + neck_hsp_tmp), 
                    (int)(pos.Y + neck_pos.Y + neck_vsp_tmp), 
                    16, 
                    16
                    );

                // extra clause for cutscene before fight
                if (!root.prog_manager.GetFlag(FLAGS.famine_started))
                    neck_rect.Y += (int)root.famine_draw_oset;

                Rectangle neck_frame_tmp = neck_frame;
                neck_frame_tmp.X += neck_frame.Width * (int)(timer * 10 % num_neck_frames);

                if (flash)
                {
                    spriteBatch.Draw(sprite, neck_rect, neck_frame_tmp, Color.Black * 0.14f);
                    spriteBatch.Draw(sprite, neck_rect, neck_frame_tmp, Color.White * 0.06f);
                }
                else
                {
                    spriteBatch.Draw(sprite, neck_rect, neck_frame_tmp, Color.Black * 0.2f);
                }


            }

            float opacity = 1f;
            if (!hurtful)
                opacity = 0.3f;

            Rectangle head_frame_tmp = frame;
            head_frame_tmp.X += frame.Width * (int)(timer * 10 % num_head_frames);

            if (root.prog_manager.GetFlag(FLAGS.charons_blessing))
                head_frame_tmp.Y += sheet_orange_oset;

            spriteBatch.Draw(sprite, drawbox, head_frame_tmp, Color.White * opacity);

            if (flash)
            {
                Rectangle head_flash_frame = head_frame_tmp;
                head_flash_frame.X += flash_xoset;
                spriteBatch.Draw(sprite, drawbox, head_flash_frame, Color.White * 0.3f);
            }
        }

        public void SetHurtful(bool hurtful)
        {
            this.hurtful = hurtful;
        }

        public override bool CheckCollision(Rectangle input)
        {
            return input.Intersects(HitBox);
        }

        public override void DebugDraw(SpriteBatch spriteBatch, Texture2D blue)
        {
            spriteBatch.Draw(blue, HitBox, Color.Blue * 0.3f);
        }

        public override Rectangle GetHitBox(Rectangle input)
        {
            return HitBox;
        }
    }

    public abstract class Alice_Abstract : Enemy
    {
        protected float hp = 44;
        protected int max_hp = 44;
        new protected StyxLevel root;
        protected Texture2D sprite;

        protected bool triggered = false;
        protected bool trigger_watch = false;
        protected bool flash = false;
        protected bool super_flash = false;
        protected bool cooldown = false;
        protected bool right = false;
        protected bool over_middle = false;
        protected bool over_two_thirds = false;
        //protected bool timers_changed = false;

        protected STATES state;
        protected STATES old_state = STATES.diagonal;
        protected int num_states;

        protected float state_timer = 999f;
        protected float flash_timer = 0f;
        protected float super_flash_timer = 0f;
        protected float second_alice_threshhold = 0.90f;

        protected Random rd = new Random();
        protected int player_dir = 1;
        protected Vector2 starting_pos;
        protected Vector2 atk_target;
        protected float vsp = 0f;

        protected int h_oset = 11;
        protected int v_oset = 14;

        protected enum STATES
        {
            strike,
            dive,
            diagonal,
            cooldown       // <--- this one HAS to be last in the order or else it breaks
        }

        protected Dictionary<STATES, float> state_threshholds;

        public Alice_Abstract(Vector2 pos, Player player, StyxLevel root)
        {
            this.pos = pos;
            this.player = player;
            this.root = root;

            starting_pos = pos;
            room = root.RealGetRoom(pos);

            hurtful = true;

            num_states = Enum.GetNames(typeof(STATES)).Length - 1;

            state_threshholds = new Dictionary<STATES, float>()
            {
                {STATES.strike,         1.36f },
                {STATES.dive,           1.36f },
                {STATES.diagonal,       1.86f },
                {STATES.cooldown,       0.30f }
            };
        }

        protected Rectangle frame = new Rectangle(0, 0, 32, 32);

        public Rectangle PositionRectangle
        { get { return new Rectangle((int)pos.X, (int)pos.Y, 32, 32); } }

        public Rectangle HitBox
        { get { return new Rectangle((int)pos.X + h_oset, (int)pos.Y + v_oset, 32 - (h_oset * 2), 32 - v_oset); } }

        protected void CycleAttacks(GameTime gameTime)
        {
            // player_dir
            player_dir = Math.Sign(player.HitBox.X + (player.HitBox.Width / 2) - (HitBox.X + (HitBox.Width / 2)));

            if (player_dir == 0)
                player_dir = 1;

            if (state_timer > state_threshholds[state])
            {
                state_timer = 0f;

                // special cooldown state for teleporting between attacks
                cooldown = !cooldown;

                if (cooldown)
                    state = STATES.cooldown;

                // change the state, save the player_dir, do attack specific setup
                else
                {
                    int next_state = rd.Next(num_states);

                    while ((STATES)next_state == old_state || (STATES)next_state == STATES.diagonal)
                        next_state = rd.Next(num_states);

                    state = (STATES)next_state;
                    old_state = (STATES)next_state;

                    // player_dir
                    player_dir = Math.Sign(player.HitBox.X + (player.HitBox.Width / 2) - (HitBox.X + (HitBox.Width / 2)));

                    if (player_dir == 0)
                        player_dir = 1;
                }
            }

            if (state == STATES.strike)
                AtkStrike(gameTime);
            else if (state == STATES.dive)
                AtkDive(gameTime);
            else if (state == STATES.diagonal)
                AtkDiagonal(gameTime);
            else if (state == STATES.cooldown)
                Cooldown(gameTime);

            state_timer += (float)gameTime.ElapsedGameTime.TotalSeconds;
        }

        protected void AtkStrike(GameTime gameTime)
        {
            int distance = 64;
            int delta = 6;

            float first_threshhold = 0.67f;
            float flash_threshhold = CONSTANTS.flash_limit / 2;

            // initial setup
            if (state_timer == 0f)
            {
                Vector2 ppos = player.GetPos();

                // don't let her spawn over the pit
                if (!root.alice_zone.Contains(new Vector2(ppos.X - distance, ppos.Y)))
                    right = false;
                else if (!root.alice_zone.Contains(new Vector2(ppos.X + distance, ppos.Y)))
                    right = true;
                else
                    right = rd.Next(2) == 0;

                if (right)
                {
                    // go right
                    pos.X = ppos.X - distance;
                    pos.Y = starting_pos.Y;

                    atk_target.X = ppos.X + (distance / 1.6f);
                    atk_target.Y = starting_pos.Y;
                }
                else
                {
                    // go left
                    pos.X = ppos.X + distance;
                    pos.Y = starting_pos.Y;

                    atk_target.X = ppos.X - (distance / 1.6f);
                    atk_target.Y = starting_pos.Y;
                }

                atk_target.X = Math.Clamp(atk_target.X, root.alice_zone.Left - h_oset, root.alice_zone.Right - PositionRectangle.Width + h_oset);

            }

            if (state_timer > first_threshhold)
                SmoothMove(gameTime, atk_target, delta);

            // animate && hurtfulness check
            hurtful = true;
            if (right)
            {
                if (state_timer <= first_threshhold)
                    frame.Y = 128;
                else if (state_timer > first_threshhold && Math.Abs(pos.X - atk_target.X) > 12)
                    frame.Y = 192;
                else
                {
                    frame.Y = 640;
                    if (GetType() == typeof(Alice_Boss))
                        hurtful = false;
                }
                    
            }
            else
            {
                if (state_timer <= first_threshhold)
                    frame.Y = 512;
                else if (state_timer > first_threshhold && Math.Abs(pos.X - atk_target.X) > 12)
                    frame.Y = 576;
                else
                {
                    frame.Y = 704;
                    if (GetType() == typeof(Alice_Boss))
                        hurtful = false;
                }
                    
            }


            if (state_timer < flash_threshhold || state_timer > state_threshholds[STATES.strike] - flash_threshhold)
                super_flash = true;
        }

        protected void AtkDive(GameTime gameTime)
        {
            float frame_factor = 60 * (float)gameTime.ElapsedGameTime.TotalSeconds;

            int delta = 16;

            float first_threshhold = 0.67f;
            float flash_threshhold = CONSTANTS.flash_limit / 2;
            float gravity = 1.8f;

            // initial setup
            if (state_timer == 0f)
            {
                Vector2 ppos = player.GetPos();

                pos.X = ppos.X;
                pos.Y = ppos.Y - 64;

                atk_target.X = ppos.X;
                atk_target.Y = pos.Y - 8;

                vsp = 0f;
            }

            // float gently upward
            if (state_timer <= first_threshhold)
            {
                SmoothMove(gameTime, atk_target, delta);
            }

            // STRIKE !!!!!!!!
            if (state_timer > first_threshhold && pos.Y != starting_pos.Y)
            {
                vsp += gravity * frame_factor;
                Wall w = root.SimpleCheckCollision(new Rectangle(HitBox.X, (int)(HitBox.Y + vsp), HitBox.Width, HitBox.Height));

                if (w != null)
                {
                    pos.Y = w.bounds.Top - PositionRectangle.Width;
                    //pos.Y = starting_pos.Y;
                    vsp = 0f;
                }

                pos.Y += vsp * frame_factor;
            }


            hurtful = true;
            if (state_timer <= first_threshhold)
                frame.Y = 256;
            else if (state_timer > first_threshhold && pos.Y != starting_pos.Y)
                frame.Y = 320;
            else
            {
                frame.Y = 768;
                if (GetType() == typeof(Alice_Boss))
                    hurtful = false;
            }

            if (state_timer < flash_threshhold || state_timer > state_threshholds[STATES.dive] - flash_threshhold)
                super_flash = true;
        }

        protected void AtkDiagonal(GameTime gameTime)
        {
            frame.Y = 64;

            // initial setup
            if (state_timer == 0f)
            {
                pos.X = player.GetPos().X - 64;
                pos.Y = player.GetPos().Y - 64;
            }
        }

        protected void Cooldown(GameTime gameTime)
        {
            pos.Y = starting_pos.Y + 128;
        }

        public void HandleFlash(GameTime gameTime)
        {
            if (flash)
            {
                flash_timer += (float)gameTime.ElapsedGameTime.TotalSeconds;

                if (flash_timer > CONSTANTS.flash_limit)
                {
                    flash = false;
                    flash_timer = 0f;
                }
            }

            if (super_flash)
            {
                super_flash_timer += (float)gameTime.ElapsedGameTime.TotalSeconds;

                if (super_flash_timer > CONSTANTS.flash_limit / 2)
                {
                    super_flash = false;
                    super_flash_timer = 0f;
                }
            }
        }

        public override void LoadAssets(Texture2D sprite)
        {
            this.sprite = sprite;
        }

        public override void DebugDraw(SpriteBatch spriteBatch, Texture2D blue)
        {
            spriteBatch.Draw(blue, HitBox, Color.Blue * 0.3f);
        }

        public override Rectangle GetHitBox(Rectangle input)
        {
            return HitBox;
        }

        public override bool CheckCollision(Rectangle input)
        {
            return input.Intersects(HitBox);
        }

        // fake functions
        public override void Draw(SpriteBatch spriteBatch)
        {
            throw new NotImplementedException();
        }

        public override void Update(GameTime gameTime)
        {
            throw new NotImplementedException();
        }
    }

    public class Alice_Boss : Alice_Abstract
    {
        private int phase = 0;
        private float cutscene_timer = 0f;

        private List<Spectral_Alice> summons = new List<Spectral_Alice>();

        public Alice_Boss(Vector2 pos, Player player, StyxLevel root) : base(pos, player, root)
        {
        }

        public override void Update(GameTime gameTime)
        {
            if (triggered && !root.prog_manager.GetFlag(FLAGS.alice_defeated))
            {
                ActualUpdate(gameTime);

                return;
            }

            else if (!root.prog_manager.GetFlag(FLAGS.alice_defeated))
            {
                if (player.HitBox.Intersects(root.alice_trigger))
                    trigger_watch = true;

                else if (player.HitBox.Y > root.alice_trigger.Y && trigger_watch)
                    root.FightAlice(this, gameTime);

                else
                    trigger_watch = false;
            }
        }

        protected void ActualUpdate(GameTime gameTime)
        {
            root.GetBossHP(hp, max_hp);

            PhaseController(gameTime);

            HandleFlash(gameTime);
        }

        protected void PhaseController(GameTime gameTime)
        {
            switch(phase)
            {
                // cycle attack
                case 0:
                    CycleAttacks(gameTime);
                    PhaseZeroToOneWatchdog(gameTime);
                    break;

                // cutscene phase
                case 1:
                    PhaseZeroToOneCutscene(gameTime);
                    break;

                // cycle attack (with friends!)
                case 2:
                    CycleAttacks(gameTime);
                    GracefulSummonTwo(gameTime);
                    break;

                case 3:
                    break;

                default:
                    break;

            }
        }

        protected void GracefulSummonTwo(GameTime gameTime)
        {
            over_middle = state_timer > state_threshholds[state] / 3;
            over_two_thirds = state_timer > state_threshholds[state] * 2 / 3;

            if (summons.Count < 2 && !cooldown)
            {
                // only spawn second alice in the middle of an attack
                if (over_middle && summons.Count < 1)
                {
                    var temp = new Spectral_Alice(starting_pos, player, root, "cycle");
                    root.AddEnemy(temp);
                    temp.LoadAssets(sprite);
                    temp.Update(gameTime);
                    summons.Add(temp);
                }

                // only spawn second alice in the middle of an attack
                if (over_two_thirds)
                {
                    var temp = new Spectral_Alice(starting_pos, player, root, "cycle");
                    root.AddEnemy(temp);
                    temp.LoadAssets(sprite);
                    temp.Update(gameTime);
                    summons.Add(temp);
                }
            }
        }

        protected void PhaseZeroToOneWatchdog(GameTime gameTime)
        {
            if (hp < max_hp * second_alice_threshhold && cooldown)
            {
                state_threshholds[STATES.dive] += 0.44f * 2;
                state_threshholds[STATES.strike] += 0.44f * 2;
                phase++;
            }
                
        }

        protected void PhaseZeroToOneCutscene(GameTime gameTime)
        {
            pos = new Vector2(root.alice_zone.Center.X, root.alice_zone.Center.Y);

            cutscene_timer += (float)gameTime.ElapsedGameTime.TotalSeconds;

            if (cutscene_timer > 1)
            {
                cutscene_timer = 0f;
                phase++;
            }
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            float transparency = 1f;
            if (!hurtful)
                transparency = 0.4f;
            spriteBatch.Draw(sprite, PositionRectangle, frame, Color.White * transparency);

            if (flash)
            {
                Rectangle flash_frame = new Rectangle(frame.X, frame.Y + 32, frame.Width, frame.Height);
                spriteBatch.Draw(sprite, PositionRectangle, flash_frame, Color.White * 0.4f);
                spriteBatch.Draw(sprite, PositionRectangle, flash_frame, Color.DodgerBlue * 0.1f);
            }

            if (super_flash)
            {
                Rectangle flash_frame = new Rectangle(frame.X, frame.Y + 32, frame.Width, frame.Height);
                spriteBatch.Draw(sprite, PositionRectangle, flash_frame, Color.White * 0.8f);
                spriteBatch.Draw(sprite, PositionRectangle, flash_frame, Color.DodgerBlue * 0.1f);
            }
        }

        public override void Damage(float damage)
        {
            if (!root.prog_manager.GetFlag(FLAGS.alice_defeated))
            {
                hp -= damage;
                flash = true;

                /**
                if (hp < 8)
                {
                    root.RemoveArrows();
                    root.ResetBossHP();
                    root.DefeatKanna(this, gt_copy);

                    flash = false;
                }
                **/
            }
        }

        public void Trigger()
        {
            triggered = true;
        }


    }

    public class Spectral_Alice : Alice_Abstract
    {
        protected String type = "";

        public Spectral_Alice(Vector2 pos, Player player, StyxLevel root, String type) : base(pos, player, root)
        {
            this.type = type;

            state_threshholds[STATES.dive] -= 0.29f;
            state_threshholds[STATES.strike] -= 0.29f;
            state_threshholds[STATES.cooldown] += 0.44f + 0.44f + 0.29f;

            state = STATES.strike;
            state_timer = 0f;
        }

        public override void Update(GameTime gameTime)
        {

            switch(type)
            {
                case "cycle":
                    CycleAttacks(gameTime);
                    break;
                default:
                    break;
            }

            HandleFlash(gameTime);
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            //frame.X = 128;

            Color c = Color.DodgerBlue;
            if (!hurtful)
                c = Color.Green;

            Rectangle flash_frame = new Rectangle(frame.X, frame.Y + 32, frame.Width, frame.Height);

            spriteBatch.Draw(sprite, PositionRectangle, flash_frame, c * 0.4f);

            //spriteBatch.Draw(sprite, PositionRectangle, frame, Color.DodgerBlue * 0.4f);

            if (flash)
            {
                spriteBatch.Draw(sprite, PositionRectangle, flash_frame, Color.White * 0.4f);
                spriteBatch.Draw(sprite, PositionRectangle, flash_frame, Color.DodgerBlue * 0.1f);
            }

            if (super_flash)
            {
                spriteBatch.Draw(sprite, PositionRectangle, flash_frame, Color.White * 0.8f);
                spriteBatch.Draw(sprite, PositionRectangle, flash_frame, Color.DodgerBlue * 0.1f);
            }
        }

        public override void Damage(float damage)
        {
            if (!root.prog_manager.GetFlag(FLAGS.alice_defeated))
            {
                flash = true;

                /**
                if (hp < 8)
                {
                    root.RemoveArrows();
                    root.ResetBossHP();
                    root.DefeatKanna(this, gt_copy);

                    flash = false;
                }
                **/
            }
        }

    }



    // generic projectiles
    public class Shockwave : Enemy
    {
        private Texture2D img;
        private Rectangle bounds;
        private bool right;
        private bool accelerate;
        private Rectangle frame;

        private float hspeed = 6f / 3;
        private float hspeed_max = 6f;
        private float acceleration = 0.07f;

        private float counter = 0f;
        private float counter_thold = 0.008f;

        private int[] past_xes =
        {
            -9999,
            -9999,
            -9999,
            -9999,
            -9999,
            -9999,
            -9999
        };

        public Rectangle HitBox
        { get { return new Rectangle((int)pos.X, (int)pos.Y, 16, 10); } }

        public Shockwave(Vector2 pos, StyxLevel root, Texture2D img, Rectangle frame, bool right, bool accelerate=true)
        {
            this.pos = pos;
            this.root = root;
            this.img = img;
            this.right = right;
            this.accelerate = accelerate;
            this.frame = frame;

            hurtful = true;
            destroy_projectile = false;
            pogoable = false;

            bounds = root.RealGetRoom(pos).bounds;
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            int mid = past_xes.Length / 2;

            for (int i = 0; i < past_xes.Length; i++)
            {
                if (past_xes[i] != -9999)
                {
                    int y_oset = Math.Abs(i - mid);

                    Rectangle one = new Rectangle(past_xes[i], HitBox.Y + (y_oset * 2), 6, 16);

                    spriteBatch.Draw(img, one, frame, Color.White);
                }
            }
        }

        public override void Update(GameTime gameTime)
        {
            float frame_factor = (float)gameTime.ElapsedGameTime.TotalSeconds * 60;

            counter += (float)gameTime.ElapsedGameTime.TotalSeconds;

            if (right)
                pos.X += hspeed * frame_factor;

            else
                pos.X += hspeed * -1 * frame_factor;

            if (counter > counter_thold)
            {
                for (int i = past_xes.Length - 1; i >= 1; i--)
                    past_xes[i] = past_xes[i - 1];

                if (right)
                    past_xes[0] = (int)pos.X + HitBox.Width - 2;
                else
                    past_xes[0] = (int)pos.X - 6;

                counter = 0;
            }

            if (accelerate)
                if (hspeed < hspeed_max)
                    hspeed = Math.Min(hspeed_max, hspeed + (acceleration * frame_factor));


            Wall check = root.SimpleCheckCollision(HitBox);

            if (check != null)
                if (check.bounds.Contains(HitBox))
                    root.RemoveEnemy(this);

            if (!bounds.Contains(HitBox))
            {
                root.RemoveEnemy(this);
            }
        }

        public override void LoadAssets(Texture2D sprite)
        {
            // nothing lol
        }






        public override void DebugDraw(SpriteBatch spriteBatch, Texture2D blue)
        {
            spriteBatch.Draw(blue, HitBox, Color.Blue * 0.3f);
        }

        public override Rectangle GetHitBox(Rectangle input)
        {
            return HitBox;
        }

        public override bool CheckCollision(Rectangle input)
        {
            return input.Intersects(HitBox);
        }
    }

    public class ArcProjectile : Enemy
    {

        private Texture2D img;
        private Rectangle bounds;
        private Vector2 traj;
        private float grav;

        private int width = 8;
        private int height = 8;

        private Rectangle frame;
        private Rectangle draw_oset;

        public Rectangle HitBox
        { get { return new Rectangle((int)pos.X - (width / 2), (int)pos.Y - (height / 2), width, height); } }

        public ArcProjectile(Vector2 pos, Vector2 traj, Level root, Texture2D img, Rectangle draw_oset, Rectangle frame, float grav = 0.09f)
        {
            this.pos = pos;
            this.traj = traj;
            this.root = root;
            this.img = img;
            this.frame = frame;
            this.draw_oset = draw_oset;
            this.grav = grav;

            hurtful = true;
            destroy_projectile = false;
            pogoable = false;

            bounds = root.RealGetRoom(pos).bounds;
        }

        public void SetHitBox(int width, int height)
        {
            this.width = width;
            this.height = height;
        }


        public override void Update(GameTime gameTime)
        {
            pos += traj * 60 * (float)gameTime.ElapsedGameTime.TotalSeconds;

            traj.Y += grav * 60 * (float)gameTime.ElapsedGameTime.TotalSeconds;

            if (!bounds.Contains(HitBox))
            {
                root.RemoveEnemy(this);
            }
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            Rectangle draw_rect = new Rectangle(HitBox.X + draw_oset.X, HitBox.Y + draw_oset.Y, draw_oset.Width, draw_oset.Height);

            spriteBatch.Draw(img, draw_rect, frame, Color.White);
        }

        public override void LoadAssets(Texture2D sprite)
        {
            // nothing lol
        }


        public override void DebugDraw(SpriteBatch spriteBatch, Texture2D blue)
        {
            spriteBatch.Draw(blue, HitBox, Color.Blue * 0.3f);
        }

        public override Rectangle GetHitBox(Rectangle input)
        {
            return HitBox;
        }

        public override bool CheckCollision(Rectangle input)
        {
            return input.Intersects(HitBox);
        }
    }

    public class Projectile : Enemy
    {
        private Texture2D sprite;
        private string type;
        private Enemy boss;

        private Rectangle frame;
        private float speed = 2f;
        private Vector2 move;
        private Vector2 diff;
        private Vector2 target;
        private Rectangle room_bounds;

        private bool flash = true;
        private float flash_timer = 0f;

        private bool backwards = true;
        private bool dir;

        public Rectangle HitBox
        { get { return new Rectangle((int)pos.X, (int)pos.Y, 12, 12); } }

        public Projectile(Vector2 pos, string type, Vector2 target, Enemy boss, Level root, Rectangle room_bounds, bool dir, Rectangle frame)
        {
            pogoable = false;
            destroy_projectile = false;

            this.pos = pos;
            this.type = type;
            this.root = root;
            this.boss = boss;
            this.room_bounds = room_bounds;
            this.dir = dir;
            this.frame = frame;

            //Vector2 player_pos = boss.GetPlayerPos();

            if (type == "aim")
            {
                Vector2 initial_mov = new Vector2(-1, 1);
                if (dir)
                    initial_mov = new Vector2(1, 1);
                move = Vector2.Normalize(initial_mov) * speed * -1.1f;
            }

            if (type == "spew")
            {
                diff = target - pos + new Vector2(16, 16);
                diff.Normalize();

                move = diff * 5 * 60;
            }


        }

        public override void LoadAssets(Texture2D sprite)
        {
            this.sprite = sprite;
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            if (flash)
                spriteBatch.Draw(root.black, HitBox, Color.White);
            else
                spriteBatch.Draw(sprite, HitBox, frame, Color.White);
        }

        public override void Update(GameTime gameTime)
        {
            if (!HitBox.Intersects(room_bounds))
                root.RemoveEnemy(this);

            pos += move * (float)gameTime.ElapsedGameTime.TotalSeconds * 60 / CONSTANTS.frame_rate;

            if (type == "aim" && move.Length() < 5)
            {
                if (move.Length() < 0.05f)
                {
                    backwards = false;
                    Vector2 player_pos = boss.GetPlayerPos();
                    diff = player_pos - pos + new Vector2(-32, -32);
                    diff = Vector2.Normalize(diff);
                }

                if (backwards)
                {
                    Vector2 initial_mov = new Vector2(-1, 1);
                    if (dir)
                        initial_mov = new Vector2(1, 1);
                    move += Vector2.Normalize(initial_mov) * 0.08f;
                }


                else
                    move += diff * 0.08f;

            }

            if (flash)
            {
                flash_timer += (float)gameTime.ElapsedGameTime.TotalSeconds;
                if (flash_timer > 0.08f)
                    flash = false;
            }
        }

        // obligatory
        public override void DebugDraw(SpriteBatch spriteBatch, Texture2D blue)
        {
            spriteBatch.Draw(blue, HitBox, Color.Blue * 0.3f);
        }
        public override bool CheckCollision(Rectangle input)
        {
            return input.Intersects(HitBox);
        }
        public override Rectangle GetHitBox(Rectangle input)
        {
            return HitBox;
        }
    }

    // miscellaneous/weird cases

    public class DeadGuy : Enemy
    {
        Rectangle loc;
        Texture2D sprite;
        Rectangle frame = new Rectangle(192, 64, 32, 32);
        Rectangle hitbox;
        ProgressionManager progMan;

        DialogueStruct[] dialogue_deadguy;

        int counter = 0;

        public DeadGuy(Rectangle loc, DialogueStruct[] dialogue_deadguy, ProgressionManager progMan, Level root)
        {
            this.loc = loc;
            hurtful = false;
            pogoable = true;
            hitbox = new Rectangle(loc.X + 8, loc.Y + 16, 13, 16);
            this.dialogue_deadguy = dialogue_deadguy;
            this.root = root;
            this.progMan = progMan;

            if (progMan.GetFlag(FLAGS.knife))
                frame.X += 32;
        }

        public override void LoadAssets(Texture2D sprite)
        {
            this.sprite = sprite;
        }

        public override void Update(GameTime gameTime)
        {
            // nothing xd (for now)
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            spriteBatch.Draw(sprite, loc, frame, Color.White);
        }

        public override void DebugDraw(SpriteBatch spriteBatch, Texture2D blue)
        {
            spriteBatch.Draw(blue, hitbox, Color.Blue * 0.3f);
        }

        public override bool CheckCollision(Rectangle input)
        {
            return input.Intersects(hitbox);
        }

        public override Rectangle GetHitBox(Rectangle input)
        {
            return hitbox;
        }

        public override void Interact()
        {
            if (!progMan.GetFlag(FLAGS.knife))
            {
                root.StartDialogue(dialogue_deadguy, 0, 'c', 25f, true);
            }
            else if (counter == 1)
            {
                root.StartDialogue(dialogue_deadguy, 3, 'c', 25f, true);
                counter++;
                frame.X = 192 + 32;
            }
            else
            {
                root.StartDialogue(dialogue_deadguy, 5, 'c', 25f, true);
                frame.X = 192 + 32;
            }
        }

        public void GetKnife()
        {
            progMan.SetFlag(FLAGS.knife);
            counter++;
            frame.X += 32;
        }
    }

    public class DeadGuyTwo : Enemy
    {
        Rectangle loc;
        Texture2D sprite;
        Rectangle frame = new Rectangle(288, 144, 32, 32);
        Rectangle hitbox;
        ProgressionManager progMan;

        DialogueStruct[] dialogue_deadguy;

        public DeadGuyTwo(Rectangle loc, DialogueStruct[] dialogue_deadguy, ProgressionManager progMan, Level root)
        {
            this.loc = loc;
            hurtful = false;
            pogoable = true;
            hitbox = new Rectangle(loc.X + 8, loc.Y + 16, 13, 16);
            this.dialogue_deadguy = dialogue_deadguy;
            this.root = root;
            this.progMan = progMan;
        }

        public override void LoadAssets(Texture2D sprite)
        {
            this.sprite = sprite;
        }

        public override void Update(GameTime gameTime)
        {
            // nothing xd (for now)
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            spriteBatch.Draw(sprite, loc, frame, Color.White);
        }

        public override void DebugDraw(SpriteBatch spriteBatch, Texture2D blue)
        {
            spriteBatch.Draw(blue, hitbox, Color.Blue * 0.3f);
        }

        public override bool CheckCollision(Rectangle input)
        {
            return input.Intersects(hitbox);
        }

        public override Rectangle GetHitBox(Rectangle input)
        {
            return hitbox;
        }

        public override void Interact()
        {
            if (!progMan.GetFlag(FLAGS.map_obtained))
            {
                root.StartDialogue(dialogue_deadguy, 0, 'c', 25f, true);
            }
            else
            {
                root.StartDialogue(dialogue_deadguy, 11, 'c', 25f, true);
            }


        }
    }

    public class Lukas_Cutscene : Enemy
    {

        new private StyxLevel root;
        private Texture2D sprite;

        private float timer = 0f;
        private int frame_reset = 4;
        private int frame_base = 0;
        private int frame_xbase = 0;
        private int frame_ybase = 0;
        private float base_y = 0;
        private float vsp = 0f;
        private string type;
        private bool flash = false;
        private bool super_flash = false;
        private float flash_timer = 0f;
        private float flash_threshhold = 0.1f;
        private float disappear_progress = 0f;
        private bool disappearing = false;
        private float dissapear_speed = 8f;

        private Rectangle frame = new Rectangle(0, 352, 32, 32);

        public Rectangle PositionRectangle
        { get { return new Rectangle((int)pos.X, (int)pos.Y, 32, 32); } }

        public bool looking
        { get; set; } = false;

        public bool clutching
        { get; set; } = false;

        public bool magic
        { get; set; } = false;

        public Lukas_Cutscene(Vector2 pos, StyxLevel root, String type)
        {
            this.pos = pos;
            this.root = root;
            this.type = type;

            base_y = pos.Y;

            hurtful = false;
            pogoable = false;
        }


        public override void LoadAssets(Texture2D sprite)
        {
            this.sprite = sprite;
        }

        public override void Update(GameTime gameTime)
        {
            if (type == "famine")
                UpdateFamine(gameTime);

            // pickup type
            else
                UpdatePickup(gameTime);
        }

        private void UpdateFamine(GameTime gameTime)
        {
            if (clutching)
                frame_ybase = 128;
            else if (looking)
                frame_ybase = 416;
            else
                frame_ybase = 32;

            frame_reset = 4;

            frame.Y = frame_ybase;

            float frame_factor = 60 / CONSTANTS.frame_rate;
            timer += (float)gameTime.ElapsedGameTime.TotalSeconds * frame_factor;
            frame.X = frame_xbase + (32 * ((int)(timer * 10) % frame_reset));

            // gentle float
            pos.Y = GentleFloat(timer, base_y, 2, 2);

            if (flash)
            {
                flash_timer += (float)gameTime.ElapsedGameTime.TotalSeconds * frame_factor;
                if (flash_timer > flash_threshhold)
                    flash = false;
            }

            if (disappearing)
            {
                disappear_progress += dissapear_speed * (float)gameTime.ElapsedGameTime.TotalSeconds * frame_factor;
                if (disappear_progress >= frame.Height)
                    root.RemoveEnemy(this);
            }
        }

        private void UpdatePickup(GameTime gameTime)
        {
            if (looking)
                frame_base = 128;
            else
                frame_base = 0;

            if (magic)
            {
                frame.Y = 384;
                frame_base = 0;
                frame_reset = 6;
            }
            else
            {
                frame.Y = 352;
                frame_reset = 4;
            }


            timer += (float)gameTime.ElapsedGameTime.TotalSeconds * (60 / CONSTANTS.frame_rate);
            frame.X = frame_base + (32 * ((int)(timer * 10) % frame_reset));
        }

        public void SetFlash()
        {
            flash = true;
            flash_timer = 0f;
        }

        public void PermanentFlash()
        {
            super_flash = true;
        }

        public void Disappear(float speed = 12f)
        {
            disappearing = true;
            dissapear_speed = speed;
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            Rectangle frame_tmp = frame;
            if (super_flash)
                frame_tmp.X += 128;

            Rectangle pos_tmp = PositionRectangle;
            if (disappearing)
            {
                frame_tmp.Height -= (int)disappear_progress;
                pos_tmp.Height -= (int)disappear_progress;
            }

            spriteBatch.Draw(sprite, pos_tmp, frame_tmp, Color.White);

            if (flash)
                spriteBatch.Draw(sprite, pos_tmp, new Rectangle(frame.X + 128, frame.Y, frame.Width, frame.Height), Color.White * 0.5f);
        }

        public override bool CheckCollision(Rectangle input)
        {
            return PositionRectangle.Intersects(input);
        }

        public override void DebugDraw(SpriteBatch spriteBatch, Texture2D blue)
        {
            //throw new NotImplementedException();
        }

        public override Rectangle GetHitBox(Rectangle input)
        {
            return PositionRectangle;
        }

        
    }

    public class Kanna_Cutscene : Enemy
    {

        new private StyxLevel root;
        private Texture2D sprite;
        private String type;
        DialogueStruct[] diastruct;

        private bool triggered = false;
        private bool trigger_watch = false;
        public bool mask = true;

        private Rectangle frame = new Rectangle(256, 64, 32, 32);

        private int h_oset = 11;
        private int v_oset = 14;

        // post-famine vars
        private Vector2 saved_start_pos;

        public Rectangle PositionRectangle
        { get { return new Rectangle((int)pos.X, (int)pos.Y, 32, 32); } }

        public Rectangle HitBox
        { get { return new Rectangle((int)pos.X + h_oset, (int)pos.Y + v_oset, 32 - (h_oset * 2), 32 - v_oset); } }

        public Kanna_Cutscene(Vector2 pos, StyxLevel root, Player player, String type, DialogueStruct[] diastruct=null)
        {
            this.pos = pos;
            this.root = root;
            this.type = type;
            this.player = player;
            this.diastruct = diastruct;

            hurtful = false;
            pogoable = false;
            destroy_projectile = false;

            if (type == "post_famine")
                saved_start_pos = new Vector2(pos.X + 23, pos.Y);
        }

        public override void Update(GameTime gameTime)
        {
            switch(type)
            {
                case "hideout":
                    if (!root.prog_manager.GetFlag(FLAGS.hideout_entered))
                    {
                        if (player.HitBox.Intersects(root.hideout_trigger))
                            trigger_watch = true;

                        else if (player.HitBox.Y < root.hideout_trigger.Y && trigger_watch && !triggered)
                        {
                            root.EnterHideout(gameTime);
                            triggered = true;
                        }


                        else
                            trigger_watch = false;
                    }
                    break;

                default:
                    // nothing
                    break;
            }

            
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            int mask_oset = 0;

            if (!mask)
                mask_oset -= 256;

            Rectangle temp_frame = new Rectangle(frame.X + mask_oset, frame.Y, frame.Width, frame.Height);

            spriteBatch.Draw(sprite, PositionRectangle, temp_frame, Color.White);

            if (type == "post_famine")
            {
                Rectangle rope = new Rectangle(
                    (int)saved_start_pos.X,
                    (int)saved_start_pos.Y,
                    1,
                    (int)(pos.Y - saved_start_pos.Y + 32)
                    );

                spriteBatch.Draw(root.black, rope, Color.Sienna);
            }
        }

        public override void Interact()
        {
            if (diastruct == null)
                return;

            switch(type)
            {
                case "hideout":
                    bool map = root.prog_manager.GetFlag(FLAGS.map_obtained);
                    bool stay_out_of_way = root.prog_manager.GetFlag(FLAGS.stay_out_of_way);
                    bool ask_hideout = root.prog_manager.GetFlag(FLAGS.ask_hideout);
                    bool ask_leaving = root.prog_manager.GetFlag(FLAGS.ask_leaving);

                    int index = 5;

                    if (stay_out_of_way && !ask_hideout)
                        index = 18;
                    else if (!stay_out_of_way && ask_hideout)
                        index = 19;
                    else if (stay_out_of_way && ask_hideout && !ask_leaving && !map)
                        index = 20;
                    else if (ask_leaving && !map)
                        index = 36;
                    else if (stay_out_of_way && ask_hideout && !ask_leaving && map)
                        index = 37;
                    else if (stay_out_of_way && ask_hideout && ask_leaving && map)
                        index = 48;

                    root.StartDialogue(diastruct, index, 'c', 25f, true);
                    break;

                default:
                    // nothing
                    break;
            }
            
        }

        public void SetFrame(Rectangle newframe)
        {
            frame = newframe;
        }



        // trivial functions

        public override void DebugDraw(SpriteBatch spriteBatch, Texture2D blue)
        {
            spriteBatch.Draw(blue, HitBox, Color.Blue * 0.3f);
        }

        public override void LoadAssets(Texture2D sprite)
        {
            this.sprite = sprite;
        }

        public override Rectangle GetHitBox(Rectangle input)
        {
            return HitBox;
        }

        public override bool CheckCollision(Rectangle input)
        {
            return input.Intersects(HitBox);
        }

    }

    public class Reaper_Cutscene : Enemy
    {
        new private StyxLevel root;

        private Texture2D sprite;
        private Rectangle frame = new Rectangle(240, 48, 48, 48);
        private String type;
        private bool trigger_watch = false;
        private bool triggered = false;
        private float base_y = 0f;

        private bool dtrig1 = false;
        private bool dtrig2 = false;
        private bool dtrig3 = false;
        private bool dtrig4 = false;

        private float timer = 0f;

        public int frame_x = 240;
        public int frame_y = 48;

        public bool flash
        { get; set; } = false;

        public bool gentle_float
        { get; set; } = true;

        public Rectangle PositionRectangle
        { get { return new Rectangle((int)pos.X, (int)pos.Y, 48, 48); } }

        public Reaper_Cutscene(Vector2 pos, StyxLevel root, Player player, String type)
        {
            this.pos = pos;
            this.root = root;
            this.type = type;
            this.player = player;

            base_y = pos.Y;

            hurtful = false;
            pogoable = false;
        }

        public override void Update(GameTime gameTime)
        {
            // entry dialogue
            if (!root.prog_manager.GetFlag(FLAGS.famine_started) && !player.GetCutscene())
            {
                if (!dtrig1 && player.GetPos().X > root.dialogue_trigger1.X)
                {
                    root.FamineDialogue();
                    dtrig1 = true;
                }

                else if (!dtrig2 && player.GetPos().X > root.dialogue_trigger2.X)
                {
                    root.FamineDialogue();
                    dtrig2 = true;
                }

                else if (!dtrig3 && player.GetPos().X > root.dialogue_trigger3.X)
                {
                    root.FamineDialogue();
                    dtrig3 = true;
                }

                else if (!dtrig4 && player.GetPos().X > root.dialogue_trigger4.X)
                {
                    root.FamineDialogue();
                    dtrig4 = true;
                }
            }

            trigger_watch = (root.famine_trigger.Intersects(player.HitBox));

            if (!triggered && trigger_watch && player.GetPos().X > root.famine_trigger.X)
            {
                root.FightFamine(gameTime);
                triggered = true;
            }
        }

        public void Animate(GameTime gameTime)
        {

            timer += (float)gameTime.ElapsedGameTime.TotalSeconds * (60 / CONSTANTS.frame_rate);

            if (gentle_float)
                pos.Y = GentleFloat(timer, base_y, 4, 1);

            frame.X = frame_x;
            frame.Y = frame_y;
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            spriteBatch.Draw(sprite, PositionRectangle, frame, Color.White);

            Rectangle flash_frame = frame;
            flash_frame.X += 384;

            if (flash)
                spriteBatch.Draw(sprite, PositionRectangle, flash_frame, Color.White);
        }

        public override void LoadAssets(Texture2D sprite)
        {
            this.sprite = sprite;
        }

        public void SetPos(Vector2 new_pos)
        {
            this.pos = new_pos;
        }



        // trivial overrides

        public override Rectangle GetHitBox(Rectangle input)
        {
            return PositionRectangle;
        }

        public override bool CheckCollision(Rectangle input)
        {
            return input.Intersects(PositionRectangle);
        }

        public override void DebugDraw(SpriteBatch spriteBatch, Texture2D blue)
        {
            // nothing
        }
    }

    public class Charon_Cutscene : Enemy
    {
        new private StyxLevel root;

        private Texture2D sprite;
        private Rectangle frame = new Rectangle(80, 0, 80, 80);
        private String type;

        public Rectangle PositionRectangle
        { get { return new Rectangle((int)pos.X, (int)pos.Y, 80, 80); } }

        private float timer = 0f;
        private float base_y = 0f;
        public float hsp
        { get; set; } = 0f;

        DialogueStruct[] dialogue_boat =
        {
            new DialogueStruct("FAREWELL\nTRAVELER", 'd', Color.Gray, 'p', false, "", 0, 270, 14, true),
            new DialogueStruct("MAY YOU REACH\nWHAT YOU SEEK", 'd', Color.Gray, 'p', true, "", 0, 270, 14, true),
        };

        public Charon_Cutscene(Vector2 pos, StyxLevel root, Player player, String type)
        {
            this.pos = pos;
            this.root = root;
            this.type = type;
            this.player = player;

            base_y = pos.Y;

            hurtful = false;
            pogoable = false;
        }

        public override void LoadAssets(Texture2D sprite)
        {
            this.sprite = sprite;
        }

        public override void Update(GameTime gameTime)
        {
            if (type == "boat")
                UpdateBoat(gameTime);
        }

        private void UpdateBoat(GameTime gameTime)
        {
            if (pos.X >= 784)
            {
                Rectangle my_room = root.GetRoom(pos);
                Rectangle player_room = root.GetRoom(root.player.GetPos());

                if (my_room != player_room && root.IsCameraStable())
                    root.RemoveEnemy(this);

                return;
            }
                

            timer += (float)gameTime.ElapsedGameTime.TotalSeconds;

            // gentle float
            if (pos.X < 750)
                pos.Y = GentleFloat(timer, base_y, 1.2f, 1);

            else if (pos.Y > base_y)
                pos.Y -= (float)gameTime.ElapsedGameTime.TotalSeconds * 2;

            pos.X += hsp * 60 / CONSTANTS.frame_rate;
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            spriteBatch.Draw(sprite, PositionRectangle, frame, Color.White);
        }

        public void SetPos(Vector2 pos)
        {
            this.pos = pos;
        }

        public Vector2 GetPos()
        {
            return pos;
        }

        public void SetFrame(Rectangle frame)
        {
            this.frame = frame;
        }

        public override void Interact()
        {
            if (type == "boat")
                root.StartDialogue(dialogue_boat, 0, 'p', 14, true);
        }

        // trivial overrides

        public override Rectangle GetHitBox(Rectangle input)
        {
            return PositionRectangle;
        }

        public override bool CheckCollision(Rectangle input)
        {
            return input.Intersects(PositionRectangle);
        }

        public override void DebugDraw(SpriteBatch spriteBatch, Texture2D blue)
        {
            // nothing
        }
    }

    public class SmallPlush : Enemy
    {
        Rectangle loc;
        Texture2D sprite;
        Rectangle frame = new Rectangle(32, 72, 8, 8);
        Rectangle hitbox;
        ProgressionManager progMan;

        DialogueStruct[] dialogue;

        int counter = 0;

        public SmallPlush(Rectangle loc, DialogueStruct[] dialogue, ProgressionManager progMan, Level root)
        {
            this.loc = loc;
            hurtful = false;
            pogoable = false;
            hitbox = new Rectangle(loc.X, loc.Y, 8, 8);
            this.dialogue = dialogue;
            this.root = root;
            this.progMan = progMan;
        }

        public override void LoadAssets(Texture2D sprite)
        {
            this.sprite = sprite;
        }

        public override void Update(GameTime gameTime)
        {
            // nothing xd (for now)
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            spriteBatch.Draw(sprite, loc, frame, Color.White);
        }

        public override void DebugDraw(SpriteBatch spriteBatch, Texture2D blue)
        {
            spriteBatch.Draw(blue, hitbox, Color.Blue * 0.3f);
        }

        public override bool CheckCollision(Rectangle input)
        {
            return input.Intersects(hitbox);
        }

        public override Rectangle GetHitBox(Rectangle input)
        {
            return hitbox;
        }

        public override void Interact()
        {
            root.StartDialogue(dialogue, 0, 'c', 25f, true);
        }
    }
}
