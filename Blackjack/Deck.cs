using System;
using System.Collections.Generic;

namespace BlackjackGame.Blackjack
{
    public class Deck
    {
        public List<Card> Cards = new List<Card>();

        public Deck()
        {
            char[] suits = { 'H', 'D', 'C', 'S' };

            foreach (char suit in suits)
            {
                for (int rank = 1; rank <= 13; rank++)
                {
                    Cards.Add(new Card(suit, rank));
                }
            }

            Shuffle();
        }

        public void Shuffle()
        {
            Random rand = new Random();

            for (int i = Cards.Count - 1; i > 0; i--)
            {
                int j = rand.Next(i + 1);

                Card temp = Cards[i];
                Cards[i] = Cards[j];
                Cards[j] = temp;
            }
        }

        public Card Draw()
        {
            if (Cards.Count == 0)
            {
                throw new Exception("Deck is empty.");
            }

            Card card = Cards[0];
            Cards.RemoveAt(0);
            return card;
        }
    }
}