using System;

namespace BlackjackGame.Blackjack
{
    public class Card
    {
        public char Suit; // H, D, C, S
        public int Rank;  // 1=Ace, 11=J, 12=Q, 13=K

        public Card(char Suit, int Rank)
        {
            this.Suit = Suit;
            this.Rank = Rank;
        }

        public string GetImageFilename()
        {
            string rankString;

            switch (Rank)
            {
                case 1:
                    rankString = "A";
                    break;
                case 11:
                    rankString = "J";
                    break;
                case 12:
                    rankString = "Q";
                    break;
                case 13:
                    rankString = "K";
                    break;
                default:
                    rankString = Rank.ToString();
                    break;
            }

            return Suit + rankString + ".png";
        }

        public int GetValue()
        {
            if (Rank == 1)
                return 11; // Ace initially 11

            if (Rank >= 11)
                return 10; // J,Q,K

            return Rank;
        }

        public override string ToString()
        {
            return GetImageFilename().Replace(".png", "");
        }
    }
}