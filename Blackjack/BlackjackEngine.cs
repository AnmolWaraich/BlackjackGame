using System;
using System.Collections.Generic;

namespace BlackjackGame.Blackjack
{
    public class BlackjackEngine
    {
        private Deck deck = new Deck();

        public List<BlackjackGame.Blackjack.Card> playerCards = new List<BlackjackGame.Blackjack.Card>();
        public List<BlackjackGame.Blackjack.Card> dealerCards = new List<BlackjackGame.Blackjack.Card>();

        public BlackjackEngine()
        {
        }

        public void Start()
        {
            playerCards.Clear();
            dealerCards.Clear();

            deck = new Deck();

            DealToPlayer();
            DealToDealer();
            DealToPlayer();
            DealToDealer();
        }

        public bool Hit()
        {
            DealToPlayer();

            if (GetPlayerSum() > 21)
            {
                return false;
            }

            return true;
        }

        public int Stand()
        {
            while (GetDealerSum() < 17)
            {
                DealToDealer();
            }

            if (GetDealerSum() > 21)
            {
                return 0; // dealer busted, player wins
            }

            if (GetDealerSum() > GetPlayerSum())
            {
                return 1; // dealer wins
            }
            else if (GetDealerSum() < GetPlayerSum())
            {
                return -1; // player wins
            }
            else
            {
                return 2; // tie
            }
        }

        public void DealToPlayer()
        {
            Card card = deck.Draw();
            playerCards.Add(card);
        }

        public void DealToDealer()
        {
            Card card = deck.Draw();
            dealerCards.Add(card);
        }

        public int GetPlayerSum()
        {
            return GetBestSum(playerCards);
        }

        public int GetDealerSum()
        {
            return GetBestSum(dealerCards);
        }

        private int GetBestSum(List<Card> cards)
        {
            int sum = 0;
            int aceCount = 0;

            foreach (Card card in cards)
            {
                if (card.Rank == 1)
                {
                    sum += 11;
                    aceCount++;
                }
                else if (card.Rank >= 11)
                {
                    sum += 10;
                }
                else
                {
                    sum += card.Rank;
                }
            }

            while (sum > 21 && aceCount > 0)
            {
                sum -= 10;
                aceCount--;
            }

            return sum;
        }
    }
}