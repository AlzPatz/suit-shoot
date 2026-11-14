using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Drawing;

namespace PatsPokerPal
{
    class FlashingTextDisplay
    {
        //Ok so this class creates an object that stores all the information i need to display flashing text
        //So can just line them up as objects in an array and check all of them to see what i need to 
        //display each time. Should make implementing on screen text a doddly doddally dobble dibs

        //Global accessible ones
        public static bool boolIsLowHealthOrShield = false;
        public static bool boolIsLowWeapon = false;
        public static bool boolIsPowerUp = false;
        public static bool boolIsTimeLeft = false;
        public static bool boolIsSuperGun = false;

        //Variables
        private Font fontText;
        private string stringText;

        private int lengthOfMessage;
        private int countlengthOfMessage;

        private double countOfFlash;
        private double speedOfFlash;
        private bool visible; //Can we currently see the message? (flashing)


        private SolidBrush brush;

        private int centreX; //Used when created
        private int centreY;

        private int posX; //Calculated so is easy to know where to draw this text
        private int posY;

        private bool alive;
        private bool end;

        private bool flash;

        private int Type;
        //Constructor
        public FlashingTextDisplay(int x, int y, string s, double speed, int l, ref Font f, ref SolidBrush b, bool fl, int type)
        {
            fontText = f;
            stringText = s;
            speedOfFlash = speed;
            brush = b;
            centreX = x;
            centreY = y;
            lengthOfMessage = l;
            countlengthOfMessage = 0;
            visible = true;
            flash = fl;

            Type = type;

            end = false; //tells the code to end (dont want to stop half way through a flash would look bad)

            alive = true;
        }


        public void UpdateAndDraw(ref Graphics graf, ref int timeamount) //Does it all
        {
            //Do it all in here

            //Update count
            countlengthOfMessage += timeamount;
            if (countlengthOfMessage > lengthOfMessage)
            {
                end = true; //End game for this!
            }

            //Update flash

            //Draw the Flashing Countdown Text
            countOfFlash += speedOfFlash * timeamount;
            if (countOfFlash > 1.0)
            {
                //reset
                countOfFlash = 0.0;

                if (!end)
                {
                    //Switch if view text or not
                    if (visible) visible = false;
                    else visible = true;
                }
                else
                {
                    alive = false;
                    visible = false;
                    switch (Type)
                    {
                        case 0:
                            break;
                        case 1:
                            boolIsPowerUp = false;
                            break;
                        case 2:
                            boolIsLowHealthOrShield = false;
                            break;
                        case 3:
                            boolIsTimeLeft = false;
                            break;
                        case 4:
                            boolIsLowWeapon = false;
                            break;
                        case 5:
                            boolIsSuperGun = false;
                            break;
                    }
                    
                }

            }

            //Now here comes the drawing bit!
            if ((flash)&&(visible) && (!end) && (alive)) //over the top, but just in case something slips through
            {
                //Work out place to put it (i know every time is bad, but this ******* thing wont work if it aint here
                posX = centreX - (int)((graf.MeasureString(stringText, fontText).Width / 2));
                posY = centreY - (int)((graf.MeasureString(stringText, fontText).Height / 2));
                graf.DrawString(stringText, fontText, brush, new Point(posX, posY));
            }

            if ((!flash)&& (!end) && (alive)) //if not flash just do it
            {
                //Work out place to put it (i know every time is bad, but this ******* thing wont work if it aint here
                posX = centreX - (int)((graf.MeasureString(stringText, fontText).Width / 2));
                posY = centreY - (int)((graf.MeasureString(stringText, fontText).Height / 2));
                graf.DrawString(stringText, fontText, brush, new Point(posX, posY));
            }

        }

        public bool ALIVE
        {
        get {return alive;}
        }

    }
}
