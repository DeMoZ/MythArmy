# Spec Delta

## Purpose

Defines Myth Army's own question panel: which of the player's words and sentences it asks, how Select Word and Build Sentence questions look and are checked, and how each answer is written into the player's shared learning progress.

## ADDED Requirements

### Requirement: Word pool of at least 50 words
A Select Word question SHALL ask a word of the player's word pool: the words of the published content base the player has a progress log for, filled up to 50 words with the first words of the vocabulary book the player has not played, in book order. The first answer on such a word SHALL create its progress log.

#### Scenario: New player
- **WHEN** a player with no word logs taps the Guard's Answer button
- **THEN** a question opens on one of the first 50 words of the vocabulary book

#### Scenario: Chang learner
- **WHEN** a player has 120 played words
- **THEN** the pool is those 120 words and no unplayed word is asked

#### Scenario: First answer creates the log
- **WHEN** a new player answers an unplayed pool word
- **THEN** that word has a progress log afterwards and Chang lists it as played

### Requirement: Sentences only from played sentences
A Build Sentence question SHALL ask a sentence of the content base that the player has a progress log for, with at least as many words as the tier places. Sentences the player never played SHALL NOT be asked.

#### Scenario: New player's sentence rows
- **WHEN** a player with no sentence logs has the Spear Thrower unlocked by level
- **THEN** the Spear Thrower row says to learn sentences of 2 or more words

#### Scenario: Short sentences only
- **WHEN** the player's played sentences all have 3 words and the War Drummer row is unlocked by level
- **THEN** the War Drummer row says to learn sentences of 4 or more words

### Requirement: Weakest item first
The panel SHALL ask the item with the lowest mark first (an unplayed pool word counts as mark 0 and never answered), the one answered longest ago among equal marks, and SHALL NOT ask the same item twice in a row while another one can be asked.

#### Scenario: Two weak words
- **WHEN** the player has words A (mark 1, answered yesterday), B (mark 1, answered last week) and C (mark 5)
- **THEN** the first question asks B and the next one asks A

### Requirement: Select Word question
A Select Word question SHALL show the prompt of its tier and offer the tier's number of options: the right one and different words of the content base, in random order. Options are Thai words when the prompt is a translation, otherwise translations in the UI language (English when that language is missing). Transliteration SHALL follow the tier.

#### Scenario: Tier 1
- **WHEN** the Guard's question opens
- **THEN** it shows a Thai word with its transliteration and a sound button, plays the word's sound, and offers 4 translations of which exactly one is right

#### Scenario: Tier 3 sound only
- **WHEN** the Twin Blades' question opens
- **THEN** only the sound is offered as the prompt and 6 translations are shown; a word without a sound file is never asked by this tier

### Requirement: Build Sentence question
A Build Sentence question SHALL hide the tier's number of words of a played sentence, chosen by the shared hidden-words rule, and offer them mixed with the tier's number of extra words from the player's word pool. The translation and transliteration SHALL follow the tier; a sound-only tier plays the sentence's word sounds in order and asks only sentences whose words all have a sound.

#### Scenario: Tier 5
- **WHEN** the Net Caster's question opens on a sentence of 5 words
- **THEN** 3 places are empty and 5 word chips are offered, with the sentence's translation shown

### Requirement: Checking an answer
The answer SHALL be checked when the player taps Check: a Select Word answer is right when the chosen option is the asked word; a Build Sentence answer is right when the placed words spell the sentence, per the shared sentence-check rule. The panel SHALL show right or wrong with the right answer; after a right answer the next question follows on its own, after a wrong one on Continue.

#### Scenario: Same spelling
- **WHEN** a sentence has two different words with the same spelling and the player swaps them
- **THEN** the answer counts as right

#### Scenario: Wrong option
- **WHEN** the player picks a wrong translation and taps Check
- **THEN** the panel marks the picked option wrong, shows the right one, and waits for Continue

### Requirement: Answers become shared progress
Every checked answer SHALL update the player's progress logs with the shared learning rules (mark, success sequence, recent answers) — for a sentence also the logs of misplaced words — and SHALL write the changed logs to the backend, so Chang shows the new marks after the game closes.

#### Scenario: Seen in Chang
- **WHEN** a hosted player answers a word right in Myth Army and goes back to Chang
- **THEN** Chang's book shows that word's raised mark without a restart

#### Scenario: Write fails
- **WHEN** the backend cannot be reached for an answer
- **THEN** the game keeps the changed logs and sends them with the next write or before exit, and the battle is not interrupted

### Requirement: Word sounds
The panel SHALL play word and sentence sounds from the published content, SHALL offer a button to play them again, and SHALL hide the button for an item without a sound file.

#### Scenario: Replay
- **WHEN** the player taps the sound button of a Tier 1 question
- **THEN** the word's sound plays again

### Requirement: Content not available
When the content base cannot be loaded, the rows SHALL say that questions are not available, the battle SHALL keep running, and the game SHALL try loading again the next time an Answer button is tapped.

#### Scenario: Offline content
- **WHEN** the content address does not answer at start
- **THEN** every row shows that questions are not available and the Guard keeps fighting wave 1
</content>
</invoke>
