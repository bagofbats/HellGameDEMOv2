using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using TiledCS;


namespace HellGame
{
    public class TutorialLevel : Level
    {
        private Texture2D tst_tutorial;
        private Texture2D spr_slime;
        private Texture2D bg_brick;
        private Texture2D spr_lukas;

        private List<EyeSwitch> switches = new List<EyeSwitch>();
        private List<Rectangle> switch_blocks_one = new List<Rectangle>();
        private List<Rectangle> switch_blocks_two = new List<Rectangle>();

        private DeadGuy dead_guy;

        

        private BigSlime slimeboss;
        private Lukas_Tutorial lukasboss = null;

        private int slime_counter = 4;

        DialogueStruct[] dialogue_ck = {
            new DialogueStruct("The torch lights up at your presence.", 'd', Color.White, 'c'),
            new DialogueStruct("You feel soothed.", 'd', Color.White, 'c', true),
            new DialogueStruct("( So many torches . . . )", 'd', Color.DodgerBlue, 'p', false, "", 45, 0),
            new DialogueStruct("( Seems like whoever runs this place isn't a fan\n  of light bulbs. )", 'd', Color.DodgerBlue, 'p', true, "", 90, 0)
        };

        DialogueStruct[] dialogue_slime = { 
            new DialogueStruct("-- Defeated Mama Slime! --", 'd', Color.White, 'c', true, "", 0, 0, 10f), 
        };

        DialogueStruct[] dialogue_deadguy = {
            new DialogueStruct("There is a knife stuck in the corpse's head.", 'd', Color.White, 'c'),
            new DialogueStruct("Leave it alone.\nPull it out.", 'o', Color.White, 'l', false, "exit 0|pull"),
            new DialogueStruct("Obtained the Silver Blade.", 'd', Color.White, 'c', true),
            new DialogueStruct("Like you, the corpse is wearing a cloak and\na wooden mask.", 'd', Color.White, 'c'),
            new DialogueStruct("There is a strange liquid leaking out of its\nskull.", 'd', Color.White, 'c', true),
            new DialogueStruct("( . . . )", 'd', Color.DodgerBlue, 'p', false, "", 45, 135),
            new DialogueStruct("( . . . Best not to dwell on it. )", 'd', Color.DodgerBlue, 'p', true, "", 90, 135)
        };

        DialogueStruct[] dialogue_ranged = {
            new DialogueStruct("Obtained the Ranger's Medallion", 'd', Color.White, 'c'),
            new DialogueStruct("Hold down the attack button to do a ranged attack!", 'd', Color.White, 'c', true)
        };

        DialogueStruct[] dialogue_chair = {
            new DialogueStruct("It's a chair.", 'd', Color.White, 'c'),
            new DialogueStruct("You don't feel like sitting down, though.", 'd', Color.White, 'c', true),
            new DialogueStruct("( My back hurts just looking at it . . . )", 'd', Color.DodgerBlue, 'p', true, "", 90, 0)
        };
        int[] chair_bps = { 0, 2 };

        DialogueStruct[] dialogue_crate = {
            new DialogueStruct("It's a crate.", 'd', Color.White, 'c'),
            new DialogueStruct("Someone is probably storing stuff in these.", 'd', Color.White, 'c', true),
            new DialogueStruct("You try to pry it open with your knife.", 'd', Color.White, 'c'),
            new DialogueStruct("It's bolted too tightly for that to work.", 'd', Color.White, 'c', true),
            new DialogueStruct("( Whatever.\n  probably just BORING stuff in there\n  anyway . . . )", 'd', Color.DodgerBlue, 'p', true, "", 90, 0)
        };
        int[] crate_bps = { 0, 2, 4 };

        DialogueStruct[] dialogue_desk = {
            new DialogueStruct("It's a desk.", 'd', Color.White, 'c'),
            new DialogueStruct("There's a paper and a pen on top of it.", 'd', Color.White, 'c'),
            new DialogueStruct("Leave it alone.\nRead the paper.", 'o', Color.White, 'l', false, "exit 0|read"),
            new DialogueStruct("Lukas, if you're reading this, don't go anywhere.\nI've gone out to look for you, but I'll be back.\nSo you should stay put for the time being.", 'd', Color.White, 'l', false, "", 0, 0, 99999999999999),
            new DialogueStruct("I'm still not sure where we are but this seems like a safe\nroom we can chill out in.\nAt least, there's no nasty red sludge in here.", 'd', Color.White, 'l', false, "", 0, 0, 99999999999999),
            new DialogueStruct("I'm really sorry we got separated like that.\nIt won't happen again, okay?\nPromise.", 'd', Color.White, 'l', false, "", 0, 0, 99999999999999),
            new DialogueStruct("Be back soon.\nLove, big sister Alice", 'd', Color.White, 'l', false, "", 0, 0, 99999999999999),
            new DialogueStruct("P.S. I found this coin lying around.\nPretty neat, huh? Maybe you could tell me where it's from.\nYou always know more about this kind of thing than I do.", 'd', Color.White, 'l', false, "", 0, 0, 99999999999999),
            new DialogueStruct("That's the end of the letter.", 'd', Color.White, 'c'),
            new DialogueStruct("The coin Alice mentioned is still there.", 'd', Color.White, 'c'),
            new DialogueStruct("You got the Strange Coin.", 'd', Color.White, 'c', true),
            new DialogueStruct("( Alice . . . Lukas . . .\n  Are they okay? )", 'd', Color.DodgerBlue, 'p', false, "", 90, 135),
            new DialogueStruct("( I want to think they are\n  but the coin is still here\n  and that corpse I pulled the knife from . . . )", 'd', Color.DodgerBlue, 'p', false, "", 45, 135),
            new DialogueStruct("( You know what, let's not think about it.\n  I'm sure they're fine. )", 'd', Color.DodgerBlue, 'p', true, "", 90, 180),
            new DialogueStruct("( Don't think about it.\n  Everything will be fine. )", 'd', Color.DodgerBlue, 'p', true, "", 90, 180)
        };
        int[] desk_bps = { 0, 11, 14 };

        DialogueStruct[] dialogue_sign = {
            // index 0
            new DialogueStruct("It's a sign.\nThere's writing on it in a language you don't recognize.", 'd', Color.White, 'c'),
            new DialogueStruct("Leave it alone.\nTry to read it anyway.", 'o', Color.White, 'l', false, "exit 0|read_sign"),

            // index 2
            new DialogueStruct("If you're playing with a controller, angling the analog stick\nto move while looking down can be awkward.", 'd', Color.Orange, 'l', false, "", 0, 0, 99999999999999),
            new DialogueStruct("There's an option to bind looking down to a button.\nThat way, looking down while moving is as easy on controller\nas it is on keyboard.", 'd', Color.Orange, 'l', false, "", 0, 0, 99999999999999),
            new DialogueStruct("Check it out in the settings menu sometime!", 'd', Color.Orange, 'l', false, "", 0, 0, 99999999999999),
            new DialogueStruct("( . . . )", 'd', Color.DodgerBlue, 'p', false, "", 90, 135),
            new DialogueStruct("( Yeah, I still don't know what this says.\n  Guess it's meant for someone else? )", 'd', Color.DodgerBlue, 'p', true, "", 45, 135),

            // index 7
            new DialogueStruct("If you're playing with a controller, angling the analog stick\nto move while looking down can be awkward.", 'd', Color.Orange, 'l', false, "", 0, 0, 99999999999999),
            new DialogueStruct("There's an option to bind looking down to a button.\nThat way, looking down while moving is as easy on controller\nas it is on keyboard.", 'd', Color.Orange, 'l', false, "", 0, 0, 99999999999999),
            new DialogueStruct("Check it out in the settings menu sometime!", 'd', Color.Orange, 'l', false, "", 0, 0, 99999999999999),
            new DialogueStruct("P.S. -- Trigo can't read text written in orange.\n         But you can!\n         So signs like these are our little secret :)", 'd', Color.Orange, 'l', true, "", 0, 0, 99999999999999),
        };
        int[] sign_bps = { 0, 2, 7 };

        DialogueStruct[] dialogue_lukas = {
            new DialogueStruct(". . .", 'd', Color.White, 'r', false, "", 180, 45),
            new DialogueStruct("You should not be here, invader.", 'd', Color.White, 'r', true, "", 180, 135, 10f),
        };

        DialogueStruct[] dialogue_charon = {
            // index 0
            new DialogueStruct("N-n-no!", 'd', Color.White, 'r', false, "", 180, 135, 10f),
            new DialogueStruct("I'm . . . \nYou . . . !", 'd', Color.White, 'r', false, "", 180, 135, 15f),
            new DialogueStruct("Me?\nWhat about me?", 'd', Color.White, 'p', false, "", 90, 0),
            new DialogueStruct("You're . . .", 'd', Color.White, 'r', false, "", 180, 135, 15f),
            new DialogueStruct("Is anyone going to tell me what the hell is going on\nhere?", 'd', Color.White, 'p', true, "", 90, 0),

            // index 5
            new DialogueStruct("Or am I supposed to just--   ", 'd', Color.White, 'p', true, "", 90, 0),

            // index 6
            new DialogueStruct("OH\nTHERE YOU ARE", 'd', Color.Gray, 'c', true, "", 0, 0, 10, true),
            new DialogueStruct("I WAS WONDERING\nWHEN I WOULD FIND YOU", 'd', Color.Gray, 'c', true, "", 0, 0, 10, true),

            // index 8
            new DialogueStruct("IT HAS BEEN A LONG TIME\nSINCE SOMEONE LIKE YOU\nENTERED THIS PLACE", 'd', Color.Gray, 'c', true),

            // index 9
            new DialogueStruct("ngh . . .", 'd', Color.White, 'p', false, "", 90, 0),
            new DialogueStruct("AWAKE?", 'd', Color.Gray, 'c', false),
            new DialogueStruct("GOOD.", 'd', Color.Gray, 'c', false),
            new DialogueStruct("who . . . ?", 'd', Color.White, 'p', false, "", 90, 0),
            new DialogueStruct("PERHAPS\nA FORMAL INTRODUCTION\nIS IN ORDER", 'd', Color.Gray, 'c', false),
            new DialogueStruct("MY NAME\nIS CHARON", 'd', Color.Gray, 'c', false),
            new DialogueStruct("I AM\nA FERRYMAN", 'd', Color.Gray, 'c', false),
            new DialogueStruct("THIS IS\nTHE RIVER STYX", 'd', Color.Gray, 'c', false),
            new DialogueStruct("Charon . . .", 'd', Color.White, 'p', false, "", 90, 0),

            // index 18
            new DialogueStruct("Who? What?\nOh, I get it. I'm dead.\nSo the Greeks were right after all?", 'o', Color.White, 'l', false, "charon1 0|charon1 1|charon1 2"),

            // index 19 -- who what
            new DialogueStruct("AH\nOF COURSE", 'd', Color.Gray, 'c', false),
            new DialogueStruct("OF COURSE\nYOU WOULD NOT KNOW", 'd', Color.Gray, 'c', false),
            new DialogueStruct("Just spit it out, man.", 'd', Color.White, 'p', false, "", 90, 0),
            new DialogueStruct("THIS IS\nTHE LAND OF THE DEAD", 'd', Color.Gray, 'c', false),
            new DialogueStruct("I AM A SHEPHERD\nFOR LOST SOULS", 'd', Color.Gray, 'c', false),
            new DialogueStruct("SUCH AS", 'd', Color.Gray, 'c', false),
            new DialogueStruct("YOU", 'd', Color.Gray, 'c', false),
            new DialogueStruct("Land of the . . .\nSo I'm dead, then?", 'd', Color.White, 'p', true, "", 90, 0),

            // index 27 -- greeks
            new DialogueStruct("PARTIALLY", 'd', Color.Gray, 'c', false),
            new DialogueStruct("RIPPLES OF THIS WORLD\nOCCASIONALLY REACH YOURS", 'd', Color.Gray, 'c', false),
            new DialogueStruct("IT IS FASCINATING\nWHICH ASPECTS\nYOUR KIND IMMORTALIZES", 'd', Color.Gray, 'c', false),
            new DialogueStruct("AND WHICH\nYOUR KIND\nDISCARDS", 'd', Color.Gray, 'c', false),
            new DialogueStruct("Discards . . .\nSo those stories didn't cover everything down here?", 'd', Color.White, 'p', false, "", 90, 0),
            new DialogueStruct("CORRECT", 'd', Color.Gray, 'c', false),
            new DialogueStruct("and, if I'm here . . .\nI must be dead?", 'd', Color.White, 'p', true, "", 90, 0),

            // index 33 -- converge
            new DialogueStruct("ONE WOULD THINK", 'd', Color.Gray, 'c', true),
            // index 34
            new DialogueStruct("Yeah, that's what--", 'd', Color.White, 'p', true, "", 90, 0),
            // index 35
            new DialogueStruct("Wait, huh?", 'd', Color.White, 'p', false, "", 90, 0),
            new DialogueStruct("REAPER", 'd', Color.Gray, 'c', false),
            new DialogueStruct("SHE IS THE ONE\nWHO CROSSES\nTHE THRESHHOLD", 'd', Color.Gray, 'c', false),
            new DialogueStruct("SHE IS THE ONE\nWHO BRINGS THEM", 'd', Color.Gray, 'c', false),
            new DialogueStruct("BRINGS\nTHE DEAD", 'd', Color.Gray, 'c', false),
            new DialogueStruct("HERE", 'd', Color.Gray, 'c', false),
            new DialogueStruct("AND", 'd', Color.Gray, 'c', false),
            new DialogueStruct("SHE IS FALLIBLE", 'd', Color.Gray, 'c', false),
            new DialogueStruct("REAPER HAS MADE\nA MISTAKE\nBRINGING YOU HERE", 'd', Color.Gray, 'c', false),
            new DialogueStruct("YOU ARE\nNOT DEAD", 'd', Color.Gray, 'c', false),
            new DialogueStruct("YOU ARE\nHER MISTAKE", 'd', Color.Gray, 'c', false),
            new DialogueStruct("Mistake . . .\nSo, are you gonna put me back or what?", 'd', Color.White, 'p', false, "", 90, 0),
            new DialogueStruct("NO", 'd', Color.Gray, 'c', false),
            new DialogueStruct("What?", 'd', Color.White, 'p', false, "", 90, 0),
            new DialogueStruct("ONLY REAPER\nCROSSES\nTHE THRESHHOLD", 'd', Color.Gray, 'c', false),
            new DialogueStruct("Then get her to do it!\nI don't care!\nI shouldn't be here, so--", 'd', Color.White, 'p', false, "", 90, 0),
            new DialogueStruct("NO", 'd', Color.Gray, 'c', false),
            new DialogueStruct(". . .", 'd', Color.White, 'p', false, "", 90, 0),
            new DialogueStruct("SHE WILL NOT\nDO IT", 'd', Color.Gray, 'c', false),
            new DialogueStruct("IT WOULD NOT BE\nORDERLY", 'd', Color.Gray, 'c', false),
            new DialogueStruct("Oh, come on!", 'd', Color.White, 'p', false, "", 90, 0),
            new DialogueStruct("How is it any more 'orderly' to keep me here\nrather than put me back where I belong!", 'd', Color.White, 'p', false, "", 90, 0),
            new DialogueStruct("SIMPLE", 'd', Color.Gray, 'c', false),
            new DialogueStruct("THE LIVING\nCAN ENTER\nTHE LAND OF THE DEAD", 'd', Color.Gray, 'c', false),
            new DialogueStruct("THE LIVING\nCAN NEVER\nLEAVE", 'd', Color.Gray, 'c', false),
            new DialogueStruct("TO MAINTAIN ORDER\nYOU WILL NOT RETURN", 'd', Color.Gray, 'c', false),
            new DialogueStruct("TO MAINTAIN ORDER\nYOU WILL BE KILLED", 'd', Color.Gray, 'c', false),
            new DialogueStruct(". . .", 'd', Color.White, 'p', true, "", 90, 0),

            // index 63
            new DialogueStruct("Sure are taking your sweet time with it . . .", 'd', Color.White, 'p', false, "", 90, 0),
            new DialogueStruct("VERY\nFUNNY", 'd', Color.Gray, 'c', false),
            new DialogueStruct("I AM\nA FERRYMAN", 'd', Color.Gray, 'c', false),
            new DialogueStruct("KILLING YOU\nIS NOT\nMY JOB", 'd', Color.Gray, 'c', false),
            new DialogueStruct("Then whose job is it?", 'd', Color.White, 'p', false, "", 90, 0),
            new DialogueStruct("DEMONS", 'd', Color.Gray, 'c', false),
            new DialogueStruct("DEMONS\nWILL KILL YOU", 'd', Color.Gray, 'c', false),
            new DialogueStruct("( Could've guessed . . . )", 'd', Color.DodgerBlue, 'p', false, "", 90, 0),
            new DialogueStruct("Well . . .\nAny way I could convince them . . . NOT to do that?", 'd', Color.White, 'p', false, "", 90, 0),
            new DialogueStruct("DISGUISE\nYOURSELF", 'd', Color.Gray, 'c', false),
            new DialogueStruct("Huh?", 'd', Color.White, 'p', false, "", 90, 0),
            new DialogueStruct("WEAR\nTHE MASK\nPROPERLY", 'd', Color.Gray, 'c', false),
            new DialogueStruct("THEY WILL THINK\nYOU ARE\nONE OF THEM", 'd', Color.Gray, 'c', false),
            new DialogueStruct("Mask . . .\nOh, this thing??", 'd', Color.White, 'p', true, "", 90, 0),

            // index 77
            new DialogueStruct("You equipped the Demon Mask", 'd', Color.White, 'c', true, "", 0, 0),

            // index 78 
            new DialogueStruct("You know, you sure are being awfully helpful for someone in league with a bunch of blood-thirsty demons.", 'd', Color.White, 'p', false, "", 90, 0),
            new DialogueStruct("I AM NOT\nIN LEAGUE\nWITH THEM", 'd', Color.Gray, 'c', false),
            new DialogueStruct("I DETEST\nREAPER", 'd', Color.Gray, 'c', false),
            new DialogueStruct("I DETEST\nHER ORDER", 'd', Color.Gray, 'c', false),
            new DialogueStruct("But not enough to help me get out, huh?", 'd', Color.White, 'p', false, "", 90, 0),
            new DialogueStruct(". . .", 'd', Color.Gray, 'c', false),
            new DialogueStruct("THE HEART", 'd', Color.Gray, 'c', false),
            new DialogueStruct("Pardon?", 'd', Color.White, 'p', false, "", 90, 0),
            new DialogueStruct("THE HEART", 'd', Color.Gray, 'c', false),
            new DialogueStruct("THAT IS WHERE\nTHE THRESHHOLD\nRESIDES", 'd', Color.Gray, 'c', false),
            new DialogueStruct("FIND IT\nAND BE FREE", 'd', Color.Gray, 'c', true),
        };
        int[] charon_bps = { 0, 5, 6, 7, 8, 9 };
        private int charon_loc = 0;

        public TutorialLevel(HellGame root, Rectangle bounds, Player player, List<TiledData> tld, Camera cam, ProgressionManager prog_manager, AudioManager audio_manager, bool debug, string name) : base(root, bounds, player, tld, cam, prog_manager, audio_manager, debug, name) 
        {
            dialogue_checkpoint = dialogue_ck;
            dialogue_second_index = 2;
            door_trans_color = Color.Black; // new Color(36, 0, 0);

            foreach (TiledData t in tld)
                foreach (TiledLayer l in t.map.Layers)
                {
                    if (l.name == "walls")
                        for (int i = 0; i < l.objects.Count(); i++)
                            AddWall(new Rectangle((int)l.objects[i].x + t.location.X,
                                                  (int)l.objects[i].y + t.location.Y,
                                                  (int)l.objects[i].width,
                                                  (int)l.objects[i].height));

                    if (l.name == "rooms")
                        for (int i = 0; i < l.objects.Count(); i++)
                            rooms.Add(new Room(new Rectangle((int)l.objects[i].x + t.location.X,
                                                             (int)l.objects[i].y + t.location.Y,
                                                             (int)l.objects[i].width,
                                                             (int)l.objects[i].height), l.objects[i].name));

                    if (l.name == "obstacles")
                        for (int i = 0; i < l.objects.Count(); i++)
                            AddObstacle(new Rectangle((int)l.objects[i].x + t.location.X,
                                                  (int)l.objects[i].y + t.location.Y,
                                                  (int)l.objects[i].width,
                                                  (int)l.objects[i].height));

                    if (l.name == "entities")
                        for (int i = 0; i < l.objects.Count(); i++)
                        {
                            if (l.objects[i].name == "player")
                                player.SetPos(new Vector2(l.objects[i].x + t.location.X, l.objects[i].y + t.location.Y));

                            if (l.objects[i].name == "checkpoint")
                            {
                                var temp = AddCheckpoint(new Rectangle((int)l.objects[i].x + t.location.X - 8, (int)l.objects[i].y + t.location.Y - 16, 16, 32));

                                if (l.objects[i].properties.Count() != 0)
                                    temp.SetSideways(true, l.objects[i].properties[0].value);
                            }

                            if (l.objects[i].name == "fake_checkpoint")
                            {
                                AddCheckpoint(new Rectangle((int)l.objects[i].x + t.location.X - 8, (int)l.objects[i].y + t.location.Y - 16, 16, 32));
                                checkpoints[checkpoints.Count - 1].visible = false;
                            }
                                
                            if (l.objects[i].name == "door")
                            {
                                var temp = new Door(new Rectangle((int)l.objects[i].x + t.location.X, (int)l.objects[i].y + t.location.Y, (int)l.objects[i].width, (int)l.objects[i].height), l.objects[i].properties[1].value, l.objects[i].properties[0].value);
                                if (l.objects[i].properties.Count() > 2)
                                    temp.SetOneWay(l.objects[i].properties[2].value);
                                doors.Add(temp);
                            }
                                
                            

                            if (l.objects[i].name == "breakable")
                            {
                                int h_bound = (int)l.objects[i].x + (int)l.objects[i].width + t.location.X;
                                int v_bound = (int)l.objects[i].y + (int)l.objects[i].height + t.location.Y;

                                for (int h = (int)l.objects[i].x + t.location.X; h < h_bound; h += 8)
                                    for (int v = (int)l.objects[i].y + t.location.Y; v < v_bound; v += 8)
                                    {
                                        AddSpecialWall(new Breakable(new Rectangle(h, v, 8, 8), this));
                                        special_walls_bounds.Add(new Rectangle(h, v, 8, 8));
                                        special_walls_types.Add("breakable");
                                    }
                            }

                            if (l.objects[i].name == "switch_one")
                            {
                                int h_bound = (int)l.objects[i].x + (int)l.objects[i].width + t.location.X;
                                int v_bound = (int)l.objects[i].y + (int)l.objects[i].height + t.location.Y;
                                switch_blocks_one.Add(new Rectangle((int)l.objects[i].x + t.location.X, (int)l.objects[i].y + t.location.Y, (int)l.objects[i].width, (int)l.objects[i].height));

                                for (int h = (int)l.objects[i].x + t.location.X; h < h_bound; h += 16)
                                    for (int v = (int)l.objects[i].y + t.location.Y; v < v_bound; v += 16)
                                    {
                                        AddSpecialWall(new SwitchBlock(new Rectangle(h, v, 16, 16), this, new Rectangle(48, 32, 16, 16)));
                                        special_walls_bounds.Add(new Rectangle(h, v, 16, 16));
                                        special_walls_types.Add("switch");
                                    }
                            }

                            if (l.objects[i].name == "switch_two")
                                switch_blocks_two.Add(new Rectangle((int)l.objects[i].x + t.location.X, (int)l.objects[i].y + t.location.Y, (int)l.objects[i].width, (int)l.objects[i].height));

                            if (l.objects[i].name == "switch")
                            {
                                var temp = new EyeSwitch(new Rectangle((int)l.objects[i].x + t.location.X, (int)l.objects[i].y + t.location.Y, 12, 12), player, this);
                                AddEnemy(temp);
                                switches.Add(temp);
                                enemy_locations.Add(new Vector2(l.objects[i].x + t.location.X, l.objects[i].y + t.location.Y));
                                enemy_types.Add("switch");
                            }

                            if (l.objects[i].name == "switch_boss")
                            {
                                var temp = new EyeSwitch(new Rectangle((int)l.objects[i].x + t.location.X, (int)l.objects[i].y + t.location.Y, 12, 12), player, this);
                                AddEnemy(temp);
                                switches.Add(temp);
                                enemy_locations.Add(new Vector2(l.objects[i].x + t.location.X, l.objects[i].y + t.location.Y));
                                enemy_types.Add("switch_boss");

                                if (!prog_manager.GetFlag(FLAGS.slime_dead))
                                    temp.SetDisabled(true);
                            }

                            if (l.objects[i].name == "slime")
                            {
                                var temp = new Vector2(l.objects[i].x + t.location.X, l.objects[i].y + t.location.Y);
                                AddEnemy(new Slime(temp, this));
                                enemy_locations.Add(temp);
                                enemy_types.Add("slime");
                            }

                            if (l.objects[i].name == "big_slime")
                            {
                                var temp = new Vector2(l.objects[i].x + t.location.X, l.objects[i].y + t.location.Y);
                                AddEnemy(new BigSlime(temp, player, this));
                                enemy_locations.Add(temp);
                                enemy_types.Add("big_slime");
                            }

                            if (l.objects[i].name == "knife_getter_guy")
                            {
                                var temp = new DeadGuy(
                                    new Rectangle((int)l.objects[i].x + t.location.X, (int)l.objects[i].y + t.location.Y, 32, 32), 
                                    dialogue_deadguy, prog_manager, this);
                                AddEnemy(temp);
                                dead_guy = temp;
                                enemy_locations.Add(new Vector2(l.objects[i].x + t.location.X, l.objects[i].y + t.location.Y));
                                enemy_types.Add("deadguy");
                            }

                            if (l.objects[i].name == "lukas_boss")
                            {
                                var temp = new Vector2(l.objects[i].x + t.location.X, l.objects[i].y + t.location.Y);
                                AddEnemy(new Lukas_Tutorial(temp, player, this));
                                enemy_locations.Add(temp);
                                enemy_types.Add("lukas_boss");
                            }

                            if (l.objects[i].name == "ranger_pickup" && !prog_manager.GetFlag(FLAGS.ranged))
                            {
                                AddInteractable(new RangerPickup(new Vector2(l.objects[i].x + t.location.X, l.objects[i].y + t.location.Y), this, prog_manager, dialogue_ranged));
                            }

                            if (l.objects[i].name == "furniture")
                            {
                                var temp = new Furniture(new Rectangle((int)l.objects[i].x + t.location.X, (int)l.objects[i].y + t.location.Y, (int)l.objects[i].width, (int)l.objects[i].height), this);
                                string value = l.objects[i].properties[0].value;

                                if (value == "desk")
                                {
                                    temp = new SecretDesk(new Rectangle((int)l.objects[i].x + t.location.X, (int)l.objects[i].y + t.location.Y, (int)l.objects[i].width, (int)l.objects[i].height), this, prog_manager);
                                    temp.SetType(dialogue_desk, desk_bps);
                                }

                                if (value == "chair")
                                    temp.SetType(dialogue_chair, chair_bps);

                                if (value == "crate")
                                    temp.SetType(dialogue_crate, crate_bps);

                                if (value == "look_down_sign")
                                {
                                    temp.SetType(dialogue_sign, sign_bps);
                                    temp.tutorial_sign = true;
                                }
                                    

                                AddInteractable(temp);
                            }

                            if (l.objects[i].name == "oneway")
                            {
                                var temp = new Rectangle((int)l.objects[i].x + t.location.X, (int)l.objects[i].y + t.location.Y, (int)l.objects[i].width, 2);
                                AddSpecialWall(new OneWay(temp, new Rectangle(32, 136, 8, 8), this));
                                special_walls_bounds.Add(temp);
                                special_walls_types.Add("oneway");
                            }
                        }

                }
        }

        public override void Load(Texture2D spr_ui, string code="")
        {
            if (code != "")
            {
                for (int i = 0; i < doors.Count; i++)
                    if (doors[i].code == code)
                    {
                        Door dst = doors[i];
                        player.SetPos(new Vector2(dst.location.X + 6, dst.location.Y - 8));
                        break;
                    }
            }

            cam.SmartSetPos(new Vector2(player.DrawBox.X - 16, player.DrawBox.Y - 16));

            base.Load(spr_ui);

            Texture2D checkpoint = root.Content.Load<Texture2D>("sprites/spr_checkpoint");
            particle_img = root.Content.Load<Texture2D>("sprites/spr_particlefx");
            tst_tutorial = root.Content.Load<Texture2D>("tilesets/tst_tutorial");
            spr_slime = root.Content.Load<Texture2D>("sprites/spr_slime");
            spr_lukas = root.Content.Load<Texture2D>("sprites/spr_lukas");
            bg_brick = root.Content.Load<Texture2D>("bgs/bg_brick2");
            // Texture2D spr_breakable = root.Content.Load<Texture2D>("spr_breakable");

            asset_map.Add(typeof(Slime), spr_slime);
            asset_map.Add(typeof(EyeSwitch), black);
            asset_map.Add(typeof(BigSlime), spr_slime);
            asset_map.Add(typeof(DeadGuy), spr_slime);
            asset_map.Add(typeof(Lukas_Tutorial), spr_lukas);

            foreach (Enemy enemy in enemies)
                enemy.LoadAssets(asset_map[enemy.GetType()]);

            foreach (Interactable i in interactables)
                i.LoadAssets(spr_slime);

            foreach (Wall wall in special_walls)
            {
                var temp = wall.GetType();

                if (temp == typeof(Breakable) || temp == typeof(SwitchBlock) || temp == typeof(OneWay))
                    wall.Load(tst_tutorial);
            }

            for (int i = 0; i < chunks.Count(); i++)
                chunks[i].Load(black);

            for (int i = 0; i < checkpoints.Count(); i++)
                checkpoints[i].Load(checkpoint);

            foreach (Checkpoint c in checkpoints)
                if (c.sideways)
                    c.GetSidewaysWall();
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
        }

        public override void Draw(SpriteBatch _spriteBatch)
        {
            DrawTiles(_spriteBatch, tst_tutorial, bg_brick);
        }

        public override void ResetUponDeath()
        {
            // reset breakable walls
            for (int i = special_walls.Count - 1; i >= 0; i--)
                RemoveSpecialWall(special_walls[i]);

            for (int i = 0; i < special_walls_bounds.Count; i++)
            {
                if (special_walls_types[i] == "breakable")
                    AddSpecialWall(new Breakable(special_walls_bounds[i], this));
                else if (special_walls_types[i] == "switch")
                    AddSpecialWall(new SwitchBlock(special_walls_bounds[i], this, new Rectangle(48, 32, 16, 16)));
                else if (special_walls_types[i] == "oneway")
                    AddSpecialWall(new OneWay(special_walls_bounds[i], new Rectangle(32, 136, 8, 8), this));
            }
                

            foreach (Wall wall in special_walls)
            {
                var temp = wall.GetType();
                if (temp == typeof(Breakable) || temp == typeof(SwitchBlock) || temp == typeof(OneWay))
                    wall.Load(tst_tutorial);
            }
                

            // respawn enemies
            for (int i = enemies.Count - 1; i >= 0; i--)
                RemoveEnemy(enemies[i]);

            for (int i = switches.Count - 1; i >= 0; i--)
                switches.Remove(switches[i]);

            for (int i = 0; i < enemy_locations.Count; i++)
            {
                if (enemy_types[i] == "slime")
                    AddEnemy(new Slime(enemy_locations[i], this));

                if (enemy_types[i] == "big_slime" && !prog_manager.GetFlag(FLAGS.slime_dead))
                    AddEnemy(new BigSlime(enemy_locations[i], player, this));


                if (enemy_types[i] == "switch")
                {
                    var temp = new EyeSwitch(new Rectangle((int)enemy_locations[i].X, (int)enemy_locations[i].Y, 12, 12), player, this);
                    AddEnemy(temp);
                    switches.Add(temp);
                }

                if (enemy_types[i] == "switch_boss")
                {
                    var temp = new EyeSwitch(new Rectangle((int)enemy_locations[i].X, (int)enemy_locations[i].Y, 12, 12), player, this);
                    AddEnemy(temp);
                    switches.Add(temp);

                    if (!prog_manager.GetFlag(FLAGS.slime_dead))
                        temp.SetDisabled(true);
                }

                if (enemy_types[i] == "deadguy")
                {
                    var temp = new DeadGuy(
                                    new Rectangle((int)enemy_locations[i].X, (int)enemy_locations[i].Y, 32, 32),
                                    dialogue_deadguy, prog_manager, this);
                    AddEnemy(temp);
                    dead_guy = temp;
                }

                if (enemy_types[i] == "lukas_boss")
                    AddEnemy(new Lukas_Tutorial(enemy_locations[i], player, this));

            }
                

            foreach (Enemy enemy in enemies)
                enemy.LoadAssets(asset_map[enemy.GetType()]);
                
        }

        public override void Switch(Room r, bool two)
        {
            bool switched = false;

            for (int i = special_walls.Count - 1; i >= 0; i--)
                if (special_walls[i].GetType() == typeof(SwitchBlock))
                    if (special_walls[i].bounds.Intersects(r.bounds))
                    {
                        special_walls[i].FlashDestroy();
                        switched = true;
                    }
                        

            if (two)
            {
                foreach (Rectangle rect in switch_blocks_two)
                    if (rect.Intersects(r.bounds))
                        for (int h = rect.X; h < rect.X + rect.Width; h += 16)
                            for (int v = rect.Y; v < rect.Y + rect.Height; v += 16)
                            {
                                var temp = new SwitchBlock(new Rectangle(h, v, 16, 16), this, new Rectangle(48, 32, 16, 16));
                                AddSpecialWall(temp);
                                temp.Load(tst_tutorial);

                                switched = true;
                            }
                                
            }
                
            else
                foreach (Rectangle rect in switch_blocks_one)
                    if (rect.Intersects(r.bounds))
                        for (int h = rect.X; h < rect.X + rect.Width; h += 16)
                            for (int v = rect.Y; v < rect.Y + rect.Height; v += 16)
                            {
                                var temp = new SwitchBlock(new Rectangle(h, v, 16, 16), this, new Rectangle(48, 32, 16, 16));
                                AddSpecialWall(temp);
                                temp.Load(tst_tutorial);

                                switched = true;
                            }

            foreach (EyeSwitch s in switches)
                if (s.GetHitBox(new Rectangle(0,0,0,0)).Intersects(r.bounds))
                    s.two = !two;

            float pitch = 0.0f;
            if (!two)
                pitch = -0.4f;

            if (switched)
                audio_manager.DelaySound(0.05f, "snap", pitch, root.audioManager.switch_volume);
        }

        public override void HandleDialogueOption(string opt_code, int choice)
        {
            if (opt_code == "")
                return;

            string[] opts = opt_code.Split('|');

            if (choice >= opts.Length)
                return;

            string[] code = opts[choice].Split(' ');

            if (code[0] == "exit")
            {
                player.LeaveDialogue();
                dialogue = false;
                dialogue_letter = 0f;
                dialogue_num = 0;
                return;
            }

            else if (code[0] == "pull")
            {
                dead_guy.GetKnife();
                dialogue_num++;
                dialogue_letter = 0f;
                opts_highlighted = 0;
            }

            else if (code[0] == "read")
            {
                prog_manager.SetFlag(FLAGS.journal_secret);
                dialogue_num++;
                dialogue_letter = 0f;
                opts_highlighted = 0;
            }

            else if (code[0] == "read_sign")
            {
                prog_manager.SetFlag(FLAGS.tutorial_sign);
                dialogue_num++;
                dialogue_letter = 0f;
                opts_highlighted = 0;
            }
        }

        public override void HandleCutscene(string code, GameTime gameTime, bool start)
        {
            base.HandleCutscene(code, gameTime, start);

            if (cutscene_code[0] == "wakeslime")
            {
                if (cutscene_timer > 0f)
                    slimeboss.UpdateSleepFX(gameTime);

                if (cutscene_timer > 1.7f)
                {
                    slimeboss.sleep = false;
                    slimeboss.shake = true;
                }

                if (cutscene_timer > 2f)
                {
                    slimeboss.shake = false;
                }


                if (cutscene_timer > 2.4f && !slimeboss.up)
                {
                    slimeboss.Update(gameTime);
                    slimeboss.up = true;
                }

                if (cutscene_timer > 3.7f)
                {
                    if (cutscene_code[1] == "")
                    {

                        // should probably get rid of magic numbers here
                        BossBlock temp1 = new BossBlock(new Rectangle(888, 960, 16, 16), this, new Rectangle(48, 112, 16, 16));
                        BossBlock temp2 = new BossBlock(new Rectangle(888, 976, 16, 16), this, new Rectangle(48, 112, 16, 16));
                        BossBlock temp3 = new BossBlock(new Rectangle(888 - 16, 960, 16, 16), this, new Rectangle(48, 112, 16, 16));
                        BossBlock temp4 = new BossBlock(new Rectangle(888 - 16, 976, 16, 16), this, new Rectangle(48, 112, 16, 16));

                        temp1.Load(tst_tutorial);
                        temp2.Load(tst_tutorial);
                        temp3.Load(tst_tutorial);
                        temp4.Load(tst_tutorial);

                        AddSpecialWall(temp1);
                        AddSpecialWall(temp2);
                        AddSpecialWall(temp3);
                        AddSpecialWall(temp4);

                        cutscene_code[1] = "_";
                    }
                    else
                    {
                        for (int i = special_walls.Count - 1; i >= 0; i--)
                            special_walls[i].Update(gameTime);
                    }
                }

                if (cutscene_timer > 4.2f)
                {
                    player.ExitCutscene();
                    cutscene = false;
                    door_trans = false;
                    slimeboss = null;
                    prog_manager.SetFlag(FLAGS.slime_started);
                }
            }

            if (cutscene_code[0] == "fightlukas")
            {
                if (cutscene_timer > 0f)
                {
                    player.SetNoInput();
                    player.DoMovement(gameTime);
                    player.DoAnimate(gameTime);

                    lukasboss.Sleep(gameTime);
                }

                if (cutscene_timer > 1.4f)
                {
                    if (cutscene_code[1] != "-")
                    {
                        cutscene_code[1] = "-";
                        StartDialogue(dialogue_lukas, 0, 'c', 10f, false);
                    }
                }

                if (cutscene_timer > 1.43f)
                {
                    if (cutscene_code[2] != "-")
                    {
                        cutscene_code[2] = "-";
                        int blocks_x = 2392;
                        int blocks_y = 368;

                        for (int i = blocks_x; i < blocks_x + 32; i += 16)
                            for (int j = blocks_y; j < blocks_y + 64; j += 16)
                            {
                                BossBlock temp1 = new BossBlock(new Rectangle(i, j, 16, 16), this, new Rectangle(48, 112, 16, 16));
                                temp1.Load(tst_tutorial);
                                AddSpecialWall(temp1);
                            }
                    }

                    else
                    {
                        for (int i = special_walls.Count - 1; i >= 0; i--)
                            special_walls[i].Update(gameTime);
                    }
                }

                if (cutscene_timer > 2f)
                {
                    lukasboss.sleep = false;
                    lukasboss = null;

                    player.ExitCutscene();
                    cutscene = false;
                    prog_manager.SetFlag(FLAGS.lukas_started);
                }
            }

            if (cutscene_code[0] == "defeatlukas")
            {
                if (cutscene_timer > 0f)
                {
                    player.SetNoInput();
                    player.DoMovement(gameTime);
                    player.DoAnimate(gameTime);

                    lukasboss.Sleep(gameTime);

                    if (cutscene_code[1] == "")
                    {
                        cutscene_code[1] = "-";
                        StartDialogue(dialogue_charon, charon_bps[charon_loc], 'c', 25f, true);
                        charon_loc++;
                    }
                }

                if (cutscene_timer > 0f && cutscene_code[2] == "" && !dialogue)
                {
                    StartDialogue(dialogue_charon, charon_bps[charon_loc], 'c', 25f, false, true, false, true);
                    cutscene_code[2] = "-";
                    charon_loc++;
                }

                if (cutscene_timer > 0f && cutscene_code[3] == "" && !dialogue)
                {
                    StartDialogue(dialogue_charon, charon_bps[charon_loc], 'c', 25f, true);
                    cutscene_code[3] = "-";
                    charon_loc++;
                }
            }
        }

        public override void DialogueActions(GameTime gameTime)
        {
            if (lukasboss != null)
                lukasboss.Sleep(gameTime);
        }

        public void WakeUpSlime(BigSlime slime, GameTime gameTime)
        {
            if (!prog_manager.GetFlag(FLAGS.slime_started))
            {
                HandleCutscene("wakeslime|", gameTime, true);
                slimeboss = slime;
            }
            else
            {
                slime.sleep = false;

                // should probably get rid of magic numbers here
                BossBlock temp1 = new BossBlock(new Rectangle(888, 960, 16, 16), this, new Rectangle(48, 112, 16, 16));
                BossBlock temp2 = new BossBlock(new Rectangle(888, 976, 16, 16), this, new Rectangle(48, 112, 16, 16));
                BossBlock temp3 = new BossBlock(new Rectangle(888 - 16, 960, 16, 16), this, new Rectangle(48, 112, 16, 16));
                BossBlock temp4 = new BossBlock(new Rectangle(888 - 16, 976, 16, 16), this, new Rectangle(48, 112, 16, 16));

                temp1.Load(tst_tutorial);
                temp2.Load(tst_tutorial);
                temp3.Load(tst_tutorial);
                temp4.Load(tst_tutorial);

                AddSpecialWall(temp1);
                AddSpecialWall(temp2);
                AddSpecialWall(temp3);
                AddSpecialWall(temp4);
            }
            
        }

        public void FightLukas(Lukas_Tutorial lukas, GameTime gameTime)
        {
            if (!prog_manager.GetFlag(FLAGS.lukas_started))
            {
                HandleCutscene("fightlukas|1|2|3|4|5|6|7", gameTime, true);
                lukasboss = lukas;
            }
            else
            {
                int blocks_x = 2392;
                int blocks_y = 368;

                lukas.sleep = false;

                for (int i = blocks_x; i < blocks_x + 32; i += 16)
                    for (int j = blocks_y; j < blocks_y + 64; j += 16)
                    {
                        BossBlock temp1 = new BossBlock(new Rectangle(i, j, 16, 16), this, new Rectangle(48, 112, 16, 16));
                        temp1.Load(tst_tutorial);
                        AddSpecialWall(temp1);
                    }
            }
        }

        public void DefeatLukas(GameTime gameTime, Lukas_Tutorial lukas_boss)
        {
            this.lukasboss = lukas_boss;

            if (!prog_manager.GetFlag(FLAGS.lukas_defeated))
            {
                HandleCutscene("defeatlukas||||||||||||||||||||||||||||||||", gameTime, true);
            }
        }

        public void DefeatSime()
        {
            slime_counter--;

            if (slime_counter != 0)
                return;

            prog_manager.SetFlag(FLAGS.slime_dead);

            Room temp = RealGetRoom(new Vector2(player.HitBox.X, player.HitBox.Y));

            Rectangle r = temp.bounds;
            Rectangle newbounds = new Rectangle(r.X, r.Y - 240, 320, 480);
            temp.Resize(newbounds);

            for (int i = rooms.Count - 1; i >= 0; i--)
                if (rooms[i].name == "Fundamentals")
                    rooms.Remove(rooms[i]);

            foreach (EyeSwitch s in switches)
                if (s.disabled)
                    s.SetDisabled(false);

            // should probably get rid of magic numbers in the vector here
            RangerPickup rpickup = new RangerPickup(new Vector2(984, 976), this, prog_manager, dialogue_ranged);
            rpickup.LoadAssets(spr_slime);
            AddInteractable(rpickup);

            StartDialogue(dialogue_slime, 0, 'c', 10f, false, false);
        }

        public void SplitSlime(BigSlime slime)
        {
            Random rnd = new Random();

            RemoveEnemy(slime);

            slime_counter = 4;

            // create four baby slimes with different speeds and bounce intervals
            var bbslime = new BabySlime(new Vector2(slime.Pos.X + rnd.Next(0, 3) - 8, slime.Pos.Y - 28), this, this);
            bbslime.LoadAssets(spr_slime);
            bbslime.SetSpeed(0.6f + (float)rnd.NextDouble()/3);
            bbslime.SetTimer(2f + (0.7f * (float)rnd.NextDouble()));
            AddEnemy(bbslime);

            bbslime = new BabySlime(new Vector2(slime.Pos.X + 13 + rnd.Next(0, 6) - 8, slime.Pos.Y - 22), this, this);
            bbslime.LoadAssets(spr_slime);
            bbslime.SetSpeed(0.6f + (float)rnd.NextDouble()/3);
            bbslime.SetTimer(2f + (0.7f * (float)rnd.NextDouble()));
            AddEnemy(bbslime);

            bbslime = new BabySlime(new Vector2(slime.Pos.X - 17 - rnd.Next(0, 6) - 8, slime.Pos.Y - 16), this, this);
            bbslime.LoadAssets(spr_slime);
            bbslime.SetSpeed(0.6f + (float)rnd.NextDouble()/3);
            bbslime.SetTimer(2f + (0.7f * (float)rnd.NextDouble()));
            AddEnemy(bbslime);

            bbslime = new BabySlime(new Vector2(slime.Pos.X - 8 - rnd.Next(0, 6) - 8, slime.Pos.Y - 4), this, this);
            bbslime.LoadAssets(spr_slime);
            bbslime.SetSpeed(0.6f + (float)rnd.NextDouble()/3);
            bbslime.SetTimer(2f + (0.7f * (float)rnd.NextDouble()));
            AddEnemy(bbslime);


            // also make some vfx
            SlimeFX particle = new SlimeFX(new Vector2(slime.Pos.X, slime.Pos.Y), particle_img, this);
            AddFX(particle);
            particle = new SlimeFX(new Vector2(slime.Pos.X - 8 - rnd.Next(0, 6), slime.Pos.Y - 4), particle_img, this);
            AddFX(particle);
            particle = new SlimeFX(new Vector2(slime.Pos.X + 7 + rnd.Next(0, 6), slime.Pos.Y - 8), particle_img, this);
            AddFX(particle);
            particle = new SlimeFX(new Vector2(slime.Pos.X + 15 + rnd.Next(0, 3), slime.Pos.Y - 2), particle_img, this);
            AddFX(particle);
            particle = new SlimeFX(new Vector2(slime.Pos.X - 16 - rnd.Next(0, 4), slime.Pos.Y - 3), particle_img, this);
            AddFX(particle);
        }
    }
}