== Welcome
Welcome Qinu! #speaker: Anthony
    ~Event ("Blocker")
 -> END
 
 == Ball
 ~Event ("HeadacheStart")
 Headache.. #speaker: Qinu
  ~Event ("HeadacheStop")
 Is this.. an air hockey arena? #speaker: Qinu
 Exactly! Ball coming in! #speaker: Anthony
    ~Event ("Ball")
    ~Event ("AnthonyActive")
    ~Event ("GoalActive")
 -> END
 
 == Abilities
  ~Event ("Blocker")
  ~Event ("Cage")
  ~Event ("ActivateAbilities")
 Winning grants you abilites. #speaker: Anthony
 Here's your first one! #speaker: Anthony
    ~Event ("GainDash")
 -> END
 
 == AbilityGained
~Event ("BlockSkip")
Activate it with the left mouse button. #speaker: Anthony 
 -> END
 
  == QHelp
  ~Event ("BlockSkip")
 Left mouse button activates your first Slot. #speaker: Anthony
 -> END
 
  ==ActivateGoals
   ~Event ("BlockSkip")
   ~Event ("GoalActive")
Now that's a dash! #speaker: Anthony
 -> END
 
   ==IntroMatchEnd
3 Goals marks Match End! #speaker: Anthony
~Event ("BarUp")
See that bar up there?
    ~Event ("BarDown")
It tracks your wins.
    ~Event ("UpdateBar")
Don't loose too much, you seem nice.
Someone new! #speaker:Bodi
 -> END
 
 == StartArchive
 Welcome Qinu! #speaker: Anthony
    ~Event ("Blocker")
     I'm Anthony the spirit of empathy.
 What am I? #speaker: Qinu
 Your a surpressed feeling. #speaker: Anthony
 A spirit held captive by your problems.
    ~Event ("Problems")
 Don't worry you are safe and stored in this data segment.
 You will be competing for your freedom.
 Let's play a bit!
    ~Event ("Ball")
    ~Event ("AnthonyActive")
        ~Event ("ActivateAbilities")
 You will be able to use 3 ability slots. #speaker: Anthony
 Here's your first one! #speaker: Anthony
    ~Event ("GainDash")
     Activate it with the left mouse button. #speaker: Anthony
         ~Event ("QHelp")
        
 ->END