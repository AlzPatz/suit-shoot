using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO; //File Operations

namespace PatsPokerPal
{
    //Reads and writes to a text file 
    //1: Number of Scores
    //2 -> Numberscores + 1: NAME SCORE VALIDATIONCODE 

    //Most methods here will be sent -
    /*
     * string[] Names
     * int NumberScores
     * int[] Scores
     * int[] validationcodes
     */

    class HighScoreTable
    {
        private int numberOfScoresFromFile = 0;

        private bool tempbool = false;
        private int tempint = 0; //Used to store how far along the i loop we got in the reader. and other random jobs
        private int tempint2 = 0; //Used to store how far along the j loop we got in the reader. and other random jobs

        private string[] DataStrings = new string[3];

        private int tempChar; //Just to hold data when moving it around (Store char as int to save casting)

        //Here is the coding algorithm to stop the easy modification of high score tables (stops n00b users with notepad anyway :))
        public int NameAndScoreToValidationCode(ref string Name, ref int score)
        {
            //To make uber secure would like to get the position of this name in the algorithm, but is more hassle than is worth!! 
            int length = Name.Length;
            char[] characters = Name.ToCharArray(); //Funky functions defines size of char array and puts string in there, thnsk! haha c# is so **** it hurts
            int multiple = 1;
            for (int l = 0; l < length; l++)
            {
                multiple = multiple * characters[l];
            }

            if (multiple < 0) multiple = multiple * -1; //Ensure +ve

            int multiple2 = 1;
            //Random sum with multiplcation and power just to mess things up
            for (int h = 0; h < length; h++)
            {
                multiple2 = multiple * (((int)characters[h]) ^ (h + 1));

            }
            if (multiple2 < 0) multiple2 = multiple2 * -1; //Ensure +ve

            int value = ((score * multiple2 + 8) ^ (multiple + 7)) / ((int)((1000.0 * multiple) / 2.7845654) / 500);

            //multiple by a 6 digit number to ensure random first six digits are filled
            value = value * 795345;
            if (value < 0) value = value * -1; //Ensure +ve

            string stringvalue = value.ToString();
            string stringfinalnumber = "";

            //Take first 6 digits of number as code!
            for (int s = 0; s < 6; s++)
            {
                if (s < stringvalue.Length) stringfinalnumber += stringvalue[s];
                else
                {
                    stringfinalnumber += "0"; //zero if not enough values
                }

            }

            int numToReturn = Convert.ToInt32(stringfinalnumber);

            return numToReturn;
        }

        public string ReadHighScoreTableToArrays(ref string[] Names, ref int[] Scores
                                                    , ref int[] ValidationCodes, ref int numHighScores, ref string FileName)
        {
            if (File.Exists(FileName))
            {

                //Create our reading object
                StreamReader READER = File.OpenText(FileName);
                //Test is of the right lenght (First LIne in Text File is number of scores
                numberOfScoresFromFile = Convert.ToInt32(READER.ReadLine());
                if (numberOfScoresFromFile != numHighScores)
                {
                    //Close file
                    READER.Close();
                    return "TableWrongSize";
                }
                else
                {
                    int x = 0;
                    tempbool = false;
                    tempint = 0;

                    //Load em up
                    for (int i = 0; i < numHighScores; i++)
                    {
                        for (int k = 0; k < 3; k++) DataStrings[k] = ""; //reset these to blank strings

                        for (int j = 0; j < 3; j++)
                        {
                            x = 0;
                            do
                            {
                                tempChar = READER.Read();
                                //Check for **** up.
                                if (tempChar == -1)
                                {
                                    tempbool = true;
                                    x = 1;
                                }
                                else
                                {
                                    if ((tempChar == 32) || ((char)tempChar == '\n')) { x = 1; } //Move to next one (if space or new line)
                                    else
                                    {
                                        DataStrings[j] += (char)tempChar;
                                    }
                                }
                            } while (x == 0);


                            if (tempbool) { tempint = i; i = numHighScores - 1; tempint2 = j; j = 2; } //break out of for loop


                        }
                        //Write our **** to our ****
                        Names[i] = DataStrings[0];
                        if (DataStrings[1] != "") Scores[i] = Convert.ToInt32(DataStrings[1]); //Cant convert "" into 0 :(
                        if (DataStrings[2] != "") ValidationCodes[i] = Convert.ToInt32(DataStrings[2]);

                    }

                    //Close file
                    READER.Close();


                    if ((tempint == numHighScores - 1) && (tempint2 == 2))
                    {

                        return "ReaderToArraysComplete";

                    }
                    else
                    {
                        return "UnExpectedEndOfFile";
                    }
                }


            }
            else
            {
                return "NoTableToOpen";
            }

            //return "Finish"; //DEFAULT, never reached

        }

        public void WriteNewBlankTable(ref string Filename, ref int Numberofscores)
        {
            StreamWriter WRITER = File.CreateText(Filename);
            WRITER.WriteLine(Numberofscores.ToString());
            string referencestring = "-----------";
            int referenceint = 0;

            for (int i = 0; i < Numberofscores; i++)
            {
                WRITER.WriteLine(referencestring + " " + referenceint.ToString() + " " + this.NameAndScoreToValidationCode(ref referencestring, ref referenceint));
            }

            WRITER.Close(); //Close file
        }

        public void WriteToTable(ref string Filename, ref int Numberofscores, ref string[] Names, ref int[] Scores)
        {
            StreamWriter WRITER = File.CreateText(Filename);
            WRITER.WriteLine(Numberofscores.ToString());
            for (int i = 0; i < Numberofscores; i++)
            {
                WRITER.WriteLine(Names[i] + " " + Scores[i].ToString() + " " + this.NameAndScoreToValidationCode(ref Names[i], ref Scores[i]));
            }
            WRITER.Close();
        }

        //Quick wrapper to check if table exists from filename (relative to program directory)
        public bool DoesTableExists(ref string Filename)
        {
            if (File.Exists(Filename)) return true;
            else return false;
        }

        public bool ValidateTable(ref string[] Names, ref int[] Scores, ref int[] ValidationCodes, ref int NumScores)
        {
            bool boolReturn = true; //All is fine at the start
            for (int i = 0; i < NumScores; i++)
            {
                //Check if correct, if not then set bool to false
                if (!(ValidationCodes[i] == NameAndScoreToValidationCode(ref Names[i], ref Scores[i]))) boolReturn = false;
            }

            return boolReturn;
        }

        public int CalculatePositionInTable(ref int Score, ref int[] TableScores, ref int NumScores)
        {
            int countnumhigher = 0;
            int pos = 0;
            for (int i = 0; i < NumScores; i++)
            {
                if (Score > TableScores[i]) countnumhigher++;
            }
            pos = NumScores - (countnumhigher - 1);

            return pos; //If off table will be Numscores + 1
        }

        public void AddScoreAndReSortArray(ref int NumScores, ref int[] Scores, ref string[] Names, ref int[] Codes, ref int HighScore, ref string Name, ref int Position)
        {
            //Count from bottom of array, copying one above to position to make room for new score
            for (int i = NumScores - 1; i > Position - 1; i--)
            {
                Scores[i] = Scores[i - 1];
                Names[i] = Names[i - 1];
                Codes[i] = Codes[i - 1];
            }
            //Set new HighScoreTable score
            Names[Position - 1] = Name;
            Scores[Position - 1] = HighScore;
            Codes[Position - 1] = this.NameAndScoreToValidationCode(ref Name, ref HighScore);
        }

        public string ChangeIntPositionToString(ref int Position)
        {
            switch (Position)
            {
                case 1: return "1st";
                case 2: return "2nd";
                case 3: return "3rd";
                case 4: return "4th";
                case 5: return "5th";
                case 6: return "6th";
                case 7: return "7th";
                case 8: return "8th";
                case 9: return "9th";
                case 10: return "10th";
                case 11: return "11th";
                case 12: return "12th";
                case 13: return "13th";
                case 14: return "14th";
                case 15: return "15th";
                case 16: return "16th";
                case 17: return "17th";
                case 18: return "18th";
                case 19: return "19th";
                case 20: return "20th";
                default: return Position.ToString() + "th"; //Just the number

            }
        }

    }
}
