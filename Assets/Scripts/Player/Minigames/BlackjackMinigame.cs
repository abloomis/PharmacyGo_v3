using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public enum BlackjackPhase
{
    Dealing,
    PlayerTurn,
    Answering,
    ChoosingCard,
    DealerTurn,
    GameEnd
}

public enum BlackjackResult
{
    PlayerWin,
    DealerWin,
    Push
}

public class BlackjackCard
{
    public int rank;
    public int suit;

    public BlackjackCard(int rank, int suit)
    {
        this.rank = rank;
        this.suit = suit;
    }

    public int BaseValue
    {
        get
        {
            if (rank == 1) return 1;
            if (rank >= 10) return 10;
            return rank;
        }
    }

    public override string ToString()
    {
        string r;
        switch (rank)
        {
            case 1: r = "A"; break;
            case 11: r = "J"; break;
            case 12: r = "Q"; break;
            case 13: r = "K"; break;
            default: r = rank.ToString(); break;
        }
        string[] suits = { "\u2660", "\u2665", "\u2666", "\u2663" };
        return r + suits[suit];
    }
}

public class BlackjackMinigame : MonoBehaviour
{
    public MinigamePilot pilot;
    public GameObject Blackjack;

    public TextMeshProUGUI playerHandText;
    public TextMeshProUGUI dealerHandText;
    public TextMeshProUGUI statusText;
    public TextMeshProUGUI questionText;

    public GameObject actionPanel;
    public GameObject questionPanel;
    public GameObject choicePanel;

    public Button hitButton;
    public Button standButton;
    public Button restartButton;
    public Button closeButton;
    public Button[] answerButtons;
    public Button[] choiceButtons;

    public Sprite[] cardSprites;
    public Sprite cardBackSprite;
    public Transform playerHandArea;
    public Transform dealerHandArea;
    public Image cardImagePrefab;
    public float handSpacing = 12f;

    public bool startOnPlay = false;
    public int testDifficulty = 0;
    public int testLevel = 0;

    public BlackjackPhase phase = BlackjackPhase.Dealing;
    public int minigameDifficulty = 0;
    public float dealerDrawDelay = 0.6f;
    public int dealerStandValue = 17;
    public int winCoins = 1;
    public int winScore = 1000;
    public int pushScore = 500;

    public Question currentQuestion;

    private List<BlackjackCard> deck = new List<BlackjackCard>();
    private List<BlackjackCard> playerHand = new List<BlackjackCard>();
    private List<BlackjackCard> dealerHand = new List<BlackjackCard>();
    private List<BlackjackCard> offeredCards = new List<BlackjackCard>();

    private int difficulty = 0;
    private int module = 0;
    private bool dealerHoleHidden = true;

    void Awake()
    {
        if (cardSprites != null)
        {
            System.Array.Sort(cardSprites, (a, b) =>
                int.Parse(a.name.Substring(a.name.LastIndexOf('_') + 1))
                .CompareTo(int.Parse(b.name.Substring(b.name.LastIndexOf('_') + 1))));
        }

        if (hitButton != null) hitButton.onClick.AddListener(Hit);
        if (standButton != null) standButton.onClick.AddListener(Stand);
        if (restartButton != null) restartButton.onClick.AddListener(RestartPlay);
        if (closeButton != null) closeButton.onClick.AddListener(CloseWindow);

        for (int i = 0; i < answerButtons.Length; i++)
        {
            int index = i;
            answerButtons[i].onClick.AddListener(() => SubmitAnswer(index));
        }
        for (int i = 0; i < choiceButtons.Length; i++)
        {
            int index = i;
            choiceButtons[i].onClick.AddListener(() => ChooseOfferedCard(index));
        }
    }

    void Start()
    {
        if (startOnPlay)
        {
            StartBlackjack(testDifficulty, testLevel);
        }
    }

    public void StartBlackjack(int d, int level)
    {
        module = level;
        minigameDifficulty = d;
        if (GameController.Instance != null) GameController.Instance.StartMinigame();
        Blackjack.SetActive(true);
        RestartPlay();
    }

    public void CloseWindow()
    {
        StopAllCoroutines();
        ClearHands();
        if (GameController.Instance != null) GameController.Instance.EndMinigame();
        Blackjack.SetActive(false);
    }

    public void RestartPlay()
    {
        StopAllCoroutines();
        ClearHands();
        BuildDeck();
        ShuffleDeck();
        currentQuestion = null;
        dealerHoleHidden = true;
        StartCoroutine(DealOpeningHands());
    }

    private void ClearHands()
    {
        playerHand.Clear();
        dealerHand.Clear();
        offeredCards.Clear();
    }

    private void BuildDeck()
    {
        deck.Clear();
        for (int s = 0; s < 4; s++)
        {
            for (int r = 1; r <= 13; r++)
            {
                deck.Add(new BlackjackCard(r, s));
            }
        }
    }

    private void ShuffleDeck()
    {
        for (int i = deck.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            BlackjackCard temp = deck[i];
            deck[i] = deck[j];
            deck[j] = temp;
        }
    }

    private BlackjackCard DrawFromDeck()
    {
        if (deck.Count == 0)
        {
            BuildDeck();
            ShuffleDeck();
        }
        BlackjackCard card = deck[deck.Count - 1];
        deck.RemoveAt(deck.Count - 1);
        return card;
    }

    public static int HandValue(List<BlackjackCard> hand)
    {
        int total = 0;
        int aces = 0;
        foreach (BlackjackCard c in hand)
        {
            total += c.BaseValue;
            if (c.rank == 1) aces++;
        }
        if (aces > 0 && total + 10 <= 21)
        {
            total += 10;
        }
        return total;
    }

    private IEnumerator DealOpeningHands()
    {
        phase = BlackjackPhase.Dealing;
        UpdatePanels();
        playerHand.Add(DrawFromDeck());
        dealerHand.Add(DrawFromDeck());
        playerHand.Add(DrawFromDeck());
        dealerHand.Add(DrawFromDeck());
        UpdateHandTexts();
        yield return null;

        if (HandValue(playerHand) == 21)
        {
            Stand();
            yield break;
        }
        phase = BlackjackPhase.PlayerTurn;
        UpdatePanels();
        SetStatus("Hit or Stand?");
    }

    public void Hit()
    {
        if (phase != BlackjackPhase.PlayerTurn) return;
        StartCoroutine(AskQuestion());
    }

    private IEnumerator AskQuestion()
    {
        phase = BlackjackPhase.Answering;
        UpdatePanels();
        SetStatus("Loading question...");
        questionText.text = "";
        yield return new WaitUntil(() => pilot.gotQuestions);
        currentQuestion = pilot.moduleManager.GetRandomQuestion(module, (int)(difficulty / 20));
        ShowQuestion(currentQuestion);
    }

    private void ShowQuestion(Question q)
    {
        questionText.text = q.question;
        SetStatus("Answer correctly to pick your card.");

        if (q.options.Count > answerButtons.Length)
        {
            Debug.LogWarning("Blackjack: question has " + q.options.Count + " options but only " + answerButtons.Length + " answer buttons.");
        }

        for (int i = 0; i < answerButtons.Length; i++)
        {
            bool show = i < q.options.Count;
            answerButtons[i].gameObject.SetActive(show);
            if (show)
            {
                answerButtons[i].GetComponentInChildren<TextMeshProUGUI>().text = q.options[i].text;
            }
        }
    }

    public void SubmitAnswer(int optionIndex)
    {
        if (phase != BlackjackPhase.Answering || currentQuestion == null) return;

        bool correct = optionIndex == currentQuestion.answerIndex;
        currentQuestion = null;

        if (correct)
        {
            OfferCardChoice();
        }
        else
        {
            BlackjackCard card = DrawFromDeck();
            GivePlayerCard(card);
            if (phase == BlackjackPhase.PlayerTurn)
            {
                SetStatus("Wrong! You got a random card: " + card + "\nHit or Stand?");
            }
        }
    }

    private void OfferCardChoice()
    {
        phase = BlackjackPhase.ChoosingCard;
        UpdatePanels();
        offeredCards.Clear();
        offeredCards.Add(DrawFromDeck());
        offeredCards.Add(DrawFromDeck());
        SetStatus("Correct! Pick a card.");

        for (int i = 0; i < choiceButtons.Length; i++)
        {
            bool show = i < offeredCards.Count;
            choiceButtons[i].gameObject.SetActive(show);
            if (show)
            {
                choiceButtons[i].image.sprite = GetCardSprite(offeredCards[i]);
            }
        }
    }

    public void ChooseOfferedCard(int index)
    {
        if (phase != BlackjackPhase.ChoosingCard) return;
        if (index < 0 || index >= offeredCards.Count) return;

        BlackjackCard chosen = offeredCards[index];
        for (int i = 0; i < offeredCards.Count; i++)
        {
            if (i != index) deck.Insert(0, offeredCards[i]);
        }
        offeredCards.Clear();
        GivePlayerCard(chosen);
    }

    private void GivePlayerCard(BlackjackCard card)
    {
        playerHand.Add(card);
        UpdateHandTexts();

        int value = HandValue(playerHand);
        if (value > 21)
        {
            EndRound(BlackjackResult.DealerWin);
        }
        else if (value == 21)
        {
            phase = BlackjackPhase.PlayerTurn;
            Stand();
        }
        else
        {
            phase = BlackjackPhase.PlayerTurn;
            UpdatePanels();
            SetStatus("Hit or Stand?");
        }
    }

    public void Stand()
    {
        if (phase != BlackjackPhase.PlayerTurn && phase != BlackjackPhase.Dealing) return;
        StartCoroutine(DealerTurn());
    }

    private IEnumerator DealerTurn()
    {
        phase = BlackjackPhase.DealerTurn;
        UpdatePanels();
        SetStatus("Dealer's turn...");
        dealerHoleHidden = false;
        UpdateHandTexts();

        while (HandValue(dealerHand) < dealerStandValue)
        {
            yield return new WaitForSeconds(dealerDrawDelay);
            dealerHand.Add(DrawFromDeck());
            UpdateHandTexts();
        }

        EndRound(DecideResult());
    }

    private BlackjackResult DecideResult()
    {
        int player = HandValue(playerHand);
        int dealer = HandValue(dealerHand);

        if (player > 21) return BlackjackResult.DealerWin;
        if (dealer > 21) return BlackjackResult.PlayerWin;
        if (player > dealer) return BlackjackResult.PlayerWin;
        if (dealer > player) return BlackjackResult.DealerWin;
        return BlackjackResult.Push;
    }

    private void EndRound(BlackjackResult result)
    {
        phase = BlackjackPhase.GameEnd;
        UpdatePanels();
        dealerHoleHidden = false;
        UpdateHandTexts();
        SetStatus(result.ToString());
        GiveRewards(result);
    }

    private void GiveRewards(BlackjackResult result)
    {
        int coins = 0;
        int score = 0;

        if (result == BlackjackResult.PlayerWin)
        {
            coins = winCoins;
            score = winScore;
        }
        else if (result == BlackjackResult.Push)
        {
            score = pushScore;
        }

        if (coins > 0 && CoinManager.Instance != null) CoinManager.Instance.AddCoin(coins);
        if (score > 0 && ScoreManager.Instance != null) ScoreManager.Instance.AddMinigameScore(score);

        SetStatus(result + "\nYou got " + coins + " coin(s) and " + score + " points");
    }

    private void UpdatePanels()
    {
        if (actionPanel != null) actionPanel.SetActive(phase == BlackjackPhase.PlayerTurn);
        if (questionPanel != null) questionPanel.SetActive(phase == BlackjackPhase.Answering);
        if (choicePanel != null) choicePanel.SetActive(phase == BlackjackPhase.ChoosingCard);
        if (restartButton != null) restartButton.gameObject.SetActive(phase == BlackjackPhase.GameEnd);
    }

    private void UpdateHandTexts()
    {
        playerHandText.text = "You: " + HandToString(playerHand) + " (" + HandValue(playerHand) + ")";
        if (dealerHoleHidden && dealerHand.Count > 1)
        {
            List<BlackjackCard> visible = new List<BlackjackCard>(dealerHand);
            visible.RemoveAt(1);
            dealerHandText.text = "Dealer: " + dealerHand[0] + " ?? (" + HandValue(visible) + " + ?)";
        }
        else
        {
            dealerHandText.text = "Dealer: " + HandToString(dealerHand) + " (" + HandValue(dealerHand) + ")";
        }

        DrawHand(playerHandArea, playerHand, false);
        DrawHand(dealerHandArea, dealerHand, dealerHoleHidden);
    }

    private Sprite GetCardSprite(BlackjackCard card)
    {
        int[] suitToColumn = { 3, 0, 2, 1 };
        return cardSprites[(card.rank - 1) * 4 + suitToColumn[card.suit]];
    }

    private void DrawHand(Transform area, List<BlackjackCard> hand, bool hideSecond)
    {
        if (area == null || cardImagePrefab == null) return;
        foreach (Transform child in area) Destroy(child.gameObject);

        HorizontalLayoutGroup layout = area.GetComponent<HorizontalLayoutGroup>();
        if (layout != null && hand.Count > 1)
        {
            float cardWidth = cardImagePrefab.rectTransform.sizeDelta.x;
            float areaWidth = ((RectTransform)area).rect.width;
            float fit = (areaWidth - cardWidth * hand.Count) / (hand.Count - 1);
            layout.spacing = Mathf.Min(handSpacing, fit);
        }

        for (int i = 0; i < hand.Count; i++)
        {
            Image img = Instantiate(cardImagePrefab, area);
            bool hidden = hideSecond && i == 1;
            img.sprite = hidden ? cardBackSprite : GetCardSprite(hand[i]);
            img.color = (hidden && cardBackSprite == null) ? new Color(0.55f, 0.12f, 0.12f, 1f) : Color.white;
        }
    }

    private string HandToString(List<BlackjackCard> hand)
    {
        List<string> parts = new List<string>();
        foreach (BlackjackCard c in hand)
        {
            parts.Add(c.ToString());
        }
        return string.Join(" ", parts);
    }

    private void SetStatus(string message)
    {
        statusText.text = message;
    }
}