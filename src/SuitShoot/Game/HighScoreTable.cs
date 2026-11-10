namespace SuitShoot.Game;

/// <summary>
/// The 2009 high-score table, sendtodan/HighScoreTable.cs ported line by line with its names: reading, the checksum,
/// validation, the blank table, the rank of a new score, inserting it and writing the table back.
/// The file (<see cref="DefaultFileName"/>, frmSuitShoot.cs:40) is text: line 1 the count, then one
/// <c>NAME SCORE VALIDATIONCODE</c> line per score (HighScoreTable.cs:9-11), CRLF as 2009 wrote it on Windows.
/// </summary>
/// <remarks>
/// <para>The 2009 methods took every parameter by <c>ref</c>; the needless <c>ref</c> on value parameters is dropped,
/// and the arrays are filled in place as 2009 did.</para>
/// </remarks>
public sealed class HighScoreTable
{
    /// <summary>
    /// HighScoreFileName (frmSuitShoot.cs:40, <c>Application.StartupPath + "\\HScore.ppp"</c>): HScore.ppp beside the
    /// executable.
    /// </summary>
    public static readonly string DefaultFileName = Path.Combine(AppContext.BaseDirectory, "HScore.ppp"); // frmSuitShoot.cs:40

    /// <summary>NumberOfHighScoresInTable (frmSuitShoot.cs:43).</summary>
    public const int NumberOfHighScoresInTable = 10; // frmSuitShoot.cs:43

    private int numberOfScoresFromFile = 0; // HighScoreTable.cs:23

    private bool tempbool = false; // HighScoreTable.cs:25
    private int tempint = 0; //Used to store how far along the i loop we got in the reader. and other random jobs // HighScoreTable.cs:26
    private int tempint2 = 0; //Used to store how far along the j loop we got in the reader. and other random jobs // HighScoreTable.cs:27 (never reset by the reader, as 2009)

    private readonly string[] DataStrings = new string[3]; // HighScoreTable.cs:29

    private int tempChar; //Just to hold data when moving it around (Store char as int to save casting) // HighScoreTable.cs:31

    /// <summary>
    /// The validation code (HighScoreTable.cs:34-79), in unchecked int arithmetic as 2009's default context had it. The
    /// double→int cast of :56 overflows for most names; .NET saturates where .NET Framework gave int.MinValue, and the
    /// final abs (:60) makes both give the same code (asset index.md). An empty name divides by zero, as in 2009 (the
    /// game only takes names of length &gt; 0, frmSuitShoot.cs:6390).
    /// </summary>
    public int NameAndScoreToValidationCode(string Name, int score)
    {
        unchecked
        {
            //To make uber secure would like to get the position of this name in the algorithm, but is more hassle than is worth!!
            int length = Name.Length; // HighScoreTable.cs:37
            char[] characters = Name.ToCharArray(); // HighScoreTable.cs:38
            int multiple = 1; // HighScoreTable.cs:39
            for (int l = 0; l < length; l++) // HighScoreTable.cs:40
            {
                multiple = multiple * characters[l]; // HighScoreTable.cs:42
            }

            if (multiple < 0) multiple = multiple * -1; //Ensure +ve // HighScoreTable.cs:45

            int multiple2 = 1; // HighScoreTable.cs:47
            //Random sum with multiplcation and power just to mess things up
            for (int h = 0; h < length; h++) // HighScoreTable.cs:49
            {
                multiple2 = multiple * (((int)characters[h]) ^ (h + 1)); // HighScoreTable.cs:51

            }
            if (multiple2 < 0) multiple2 = multiple2 * -1; //Ensure +ve // HighScoreTable.cs:54

            int value = ((score * multiple2 + 8) ^ (multiple + 7)) / ((int)((1000.0 * multiple) / 2.7845654) / 500); // HighScoreTable.cs:56

            //multiple by a 6 digit number to ensure random first six digits are filled
            value = value * 795345; // HighScoreTable.cs:59
            if (value < 0) value = value * -1; //Ensure +ve // HighScoreTable.cs:60

            string stringvalue = value.ToString(); // HighScoreTable.cs:62
            string stringfinalnumber = ""; // HighScoreTable.cs:63

            //Take first 6 digits of number as code!
            for (int s = 0; s < 6; s++) // HighScoreTable.cs:66
            {
                if (s < stringvalue.Length) stringfinalnumber += stringvalue[s]; // HighScoreTable.cs:68
                else
                {
                    stringfinalnumber += "0"; //zero if not enough values // HighScoreTable.cs:71
                }

            }

            int numToReturn = Convert.ToInt32(stringfinalnumber); // HighScoreTable.cs:76

            return numToReturn; // HighScoreTable.cs:78
        }
    }

    /// <summary>
    /// HighScoreTable.cs:81-167, verbatim. Fields split on a space or '\n'; a CRLF file leaves '\r' at the end of each
    /// line's last field, which <see cref="Convert.ToInt32(string)"/> ignores as trailing white space. 2009 quirk, kept:
    /// <c>tempint</c> is only set on end of file (:131), so a whole file with a trailing newline returns
    /// "UnExpectedEndOfFile"; no caller reads the result (frmSuitShoot.cs:2269, :2275, :2285).
    /// </summary>
    public string ReadHighScoreTableToArrays(string[] Names, int[] Scores
                                                , int[] ValidationCodes, int numHighScores, string FileName)
    {
        if (File.Exists(FileName)) // HighScoreTable.cs:84
        {

            //Create our reading object
            StreamReader READER = File.OpenText(FileName); // HighScoreTable.cs:88
            //Test is of the right lenght (First LIne in Text File is number of scores
            numberOfScoresFromFile = Convert.ToInt32(READER.ReadLine()); // HighScoreTable.cs:90
            if (numberOfScoresFromFile != numHighScores) // HighScoreTable.cs:91
            {
                //Close file
                READER.Close(); // HighScoreTable.cs:94
                return "TableWrongSize"; // HighScoreTable.cs:95
            }
            else
            {
                int x = 0; // HighScoreTable.cs:99
                tempbool = false; // HighScoreTable.cs:100
                tempint = 0; // HighScoreTable.cs:101

                //Load em up
                for (int i = 0; i < numHighScores; i++) // HighScoreTable.cs:104
                {
                    for (int k = 0; k < 3; k++) DataStrings[k] = ""; //reset these to blank strings // HighScoreTable.cs:106

                    for (int j = 0; j < 3; j++) // HighScoreTable.cs:108
                    {
                        x = 0; // HighScoreTable.cs:110
                        do
                        {
                            tempChar = READER.Read(); // HighScoreTable.cs:113
                            //Check for **** up.
                            if (tempChar == -1) // HighScoreTable.cs:115
                            {
                                tempbool = true; // HighScoreTable.cs:117
                                x = 1; // HighScoreTable.cs:118
                            }
                            else
                            {
                                if ((tempChar == 32) || ((char)tempChar == '\n')) { x = 1; } //Move to next one (if space or new line) // HighScoreTable.cs:122
                                else
                                {
                                    DataStrings[j] += (char)tempChar; // HighScoreTable.cs:125
                                }
                            }
                        } while (x == 0); // HighScoreTable.cs:128


                        if (tempbool) { tempint = i; i = numHighScores - 1; tempint2 = j; j = 2; } //break out of for loop // HighScoreTable.cs:131


                    }
                    //Write our **** to our ****
                    Names[i] = DataStrings[0]; // HighScoreTable.cs:136
                    if (DataStrings[1] != "") Scores[i] = Convert.ToInt32(DataStrings[1]); //Cant convert "" into 0 :( // HighScoreTable.cs:137
                    if (DataStrings[2] != "") ValidationCodes[i] = Convert.ToInt32(DataStrings[2]); // HighScoreTable.cs:138

                }

                //Close file
                READER.Close(); // HighScoreTable.cs:143


                if ((tempint == numHighScores - 1) && (tempint2 == 2)) // HighScoreTable.cs:146
                {

                    return "ReaderToArraysComplete"; // HighScoreTable.cs:149

                }
                else
                {
                    return "UnExpectedEndOfFile"; // HighScoreTable.cs:154
                }
            }


        }
        else
        {
            return "NoTableToOpen"; // HighScoreTable.cs:162
        }
    }

    /// <summary>
    /// HighScoreTable.cs:169-182: the count, then <paramref name="Numberofscores"/> lines of
    /// <c>----------- 0 103394</c>. Lines end in CRLF as 2009's StreamWriter wrote them on Windows.
    /// </summary>
    public void WriteNewBlankTable(string Filename, int Numberofscores)
    {
        StreamWriter WRITER = File.CreateText(Filename); // HighScoreTable.cs:171
        WRITER.NewLine = "\r\n"; // 2009 ran on Windows (Environment.NewLine); the file is CRLF on every platform
        WRITER.WriteLine(Numberofscores.ToString()); // HighScoreTable.cs:172
        string referencestring = "-----------"; // HighScoreTable.cs:173
        int referenceint = 0; // HighScoreTable.cs:174

        for (int i = 0; i < Numberofscores; i++) // HighScoreTable.cs:176
        {
            WRITER.WriteLine(referencestring + " " + referenceint.ToString() + " " + this.NameAndScoreToValidationCode(referencestring, referenceint)); // HighScoreTable.cs:178
        }

        WRITER.Close(); //Close file // HighScoreTable.cs:181
    }

    /// <summary>
    /// HighScoreTable.cs:184-193: the count, then one <c>NAME SCORE CODE</c> line per row, the code recomputed from the
    /// name and score. Lines end in CRLF as 2009's StreamWriter wrote them on Windows (as <see cref="WriteNewBlankTable"/>).
    /// </summary>
    public void WriteToTable(string Filename, int Numberofscores, string[] Names, int[] Scores)
    {
        StreamWriter WRITER = File.CreateText(Filename); // HighScoreTable.cs:186
        WRITER.NewLine = "\r\n"; // 2009 ran on Windows (Environment.NewLine); the file is CRLF on every platform
        WRITER.WriteLine(Numberofscores.ToString()); // HighScoreTable.cs:187
        for (int i = 0; i < Numberofscores; i++) // HighScoreTable.cs:188
        {
            WRITER.WriteLine(Names[i] + " " + Scores[i].ToString() + " " + this.NameAndScoreToValidationCode(Names[i], Scores[i])); // HighScoreTable.cs:190
        }
        WRITER.Close(); // HighScoreTable.cs:192
    }

    //Quick wrapper to check if table exists from filename (relative to program directory)
    /// <summary>HighScoreTable.cs:196-200.</summary>
    public bool DoesTableExists(string Filename)
    {
        if (File.Exists(Filename)) return true; // HighScoreTable.cs:198
        else return false; // HighScoreTable.cs:199
    }

    /// <summary>HighScoreTable.cs:202-212: true when every row's code matches its name and score.</summary>
    public bool ValidateTable(string[] Names, int[] Scores, int[] ValidationCodes, int NumScores)
    {
        bool boolReturn = true; //All is fine at the start // HighScoreTable.cs:204
        for (int i = 0; i < NumScores; i++) // HighScoreTable.cs:205
        {
            //Check if correct, if not then set bool to false
            if (!(ValidationCodes[i] == NameAndScoreToValidationCode(Names[i], Scores[i]))) boolReturn = false; // HighScoreTable.cs:208
        }

        return boolReturn; // HighScoreTable.cs:211
    }

    /// <summary>
    /// HighScoreTable.cs:214-225, verbatim: one more than the number of rows <paramref name="Score"/> beats, counted
    /// from the bottom. A score off the table gives <paramref name="NumScores"/> + 1. 2009 quirk, kept: the game takes
    /// a position below <paramref name="NumScores"/> as a high score (frmSuitShoot.cs:1808), so beating only the last
    /// row (position <paramref name="NumScores"/>) does not make the table.
    /// </summary>
    public int CalculatePositionInTable(int Score, int[] TableScores, int NumScores)
    {
        int countnumhigher = 0; // HighScoreTable.cs:216
        int pos = 0; // HighScoreTable.cs:217
        for (int i = 0; i < NumScores; i++) // HighScoreTable.cs:218
        {
            if (Score > TableScores[i]) countnumhigher++; // HighScoreTable.cs:220
        }
        pos = NumScores - (countnumhigher - 1); // HighScoreTable.cs:222

        return pos; //If off table will be Numscores + 1 // HighScoreTable.cs:224
    }

    /// <summary>
    /// HighScoreTable.cs:227-240, verbatim: moves the rows from <paramref name="Position"/> down by one (the last row
    /// falls off) and puts the new name, score and code at row <paramref name="Position"/> (1-based).
    /// </summary>
    public void AddScoreAndReSortArray(int NumScores, int[] Scores, string[] Names, int[] Codes, int HighScore, string Name, int Position)
    {
        //Count from bottom of array, copying one above to position to make room for new score
        for (int i = NumScores - 1; i > Position - 1; i--) // HighScoreTable.cs:230
        {
            Scores[i] = Scores[i - 1]; // HighScoreTable.cs:232
            Names[i] = Names[i - 1]; // HighScoreTable.cs:233
            Codes[i] = Codes[i - 1]; // HighScoreTable.cs:234
        }
        //Set new HighScoreTable score
        Names[Position - 1] = Name; // HighScoreTable.cs:237
        Scores[Position - 1] = HighScore; // HighScoreTable.cs:238
        Codes[Position - 1] = this.NameAndScoreToValidationCode(Name, HighScore); // HighScoreTable.cs:239
    }

    /// <summary>HighScoreTable.cs:242-269, verbatim: "1st", "2nd", "3rd", "4th" … "20th", else the number + "th".</summary>
    public string ChangeIntPositionToString(int Position)
    {
        switch (Position) // HighScoreTable.cs:244
        {
            case 1: return "1st"; // HighScoreTable.cs:246
            case 2: return "2nd"; // HighScoreTable.cs:247
            case 3: return "3rd"; // HighScoreTable.cs:248
            case 4: return "4th"; // HighScoreTable.cs:249
            case 5: return "5th"; // HighScoreTable.cs:250
            case 6: return "6th"; // HighScoreTable.cs:251
            case 7: return "7th"; // HighScoreTable.cs:252
            case 8: return "8th"; // HighScoreTable.cs:253
            case 9: return "9th"; // HighScoreTable.cs:254
            case 10: return "10th"; // HighScoreTable.cs:255
            case 11: return "11th"; // HighScoreTable.cs:256
            case 12: return "12th"; // HighScoreTable.cs:257
            case 13: return "13th"; // HighScoreTable.cs:258
            case 14: return "14th"; // HighScoreTable.cs:259
            case 15: return "15th"; // HighScoreTable.cs:260
            case 16: return "16th"; // HighScoreTable.cs:261
            case 17: return "17th"; // HighScoreTable.cs:262
            case 18: return "18th"; // HighScoreTable.cs:263
            case 19: return "19th"; // HighScoreTable.cs:264
            case 20: return "20th"; // HighScoreTable.cs:265
            default: return Position.ToString() + "th"; //Just the number // HighScoreTable.cs:266

        }
    }
}
