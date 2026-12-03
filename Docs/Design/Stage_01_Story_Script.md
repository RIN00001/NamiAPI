# NAMI API story script and gameplay proposal

Stage 1 review draft · 15 November 2026 · English dialogue

Archived first-draft snapshot. The current, authoritative script is the [Google Docs review copy](https://docs.google.com/document/d/1AnieBVGsw8Js98FNk8aYjF3vLRBn3k1Ufdo9XX3cMQ4/edit), revised on 15 November to put awareness of AI-industry water consumption and downstream community effects at the center. Use that live document for later assets and implementation; this snapshot does not contain those revisions.

This is the proposed narrative source for the next version of NAMI API. It replaces the prototype's disconnected useful-versus-junk requests with a seven-day story about people asking for defensible things that cannot all be provided. The tone is darker character drama with difficult tradeoffs. The visual direction remains bright, original anime-inspired pixel art.

This is a review draft for story and gameplay. The Google Doc is the review copy; later approved art and other assets will be delivered in ZIP packages with previews and a file manifest. The current Unity game remains unchanged. Character art and implementation follow separate reviews.

## The premise

In the coastal city of Kota Sagara, the public NAMI bureau helps residents turn problems into letters, schedules, translations, and technical analyses. Its AI machines are fast, useful, and cooled with water drawn from the same constrained network that supplies the city.

Nami Pradana takes a seven-day emergency operator contract. On her first morning, she is asked to correct a ration notice. A clearer answer will not, by itself, give the customer water.

By the fourth day, she learns that the bureau's protected supply rests on a demand calculation that excludes homes without registered meters. An unsafe recycling connection explains why the bureau still needs clean cooling water. It does not explain why an emergency arrangement has been renewed for years without counting the people it harms.

An allocation hearing takes place at the end of day seven. Nami must help build a public challenge, negotiate a restricted-service compact, or prepare the bureau to close. Evidence requires work. Cooperation requires promises. Every computation consumes part of the reserve needed to carry out either plan.

The question is not whether AI is good or bad. It is: **Who gets to call a problem solved, and who carries the cost when they do?**

Working subtitle: **The Water We Owe**. The game title remains **NAMI API**.

## Rules of this world

- NAMI is a municipal assistance system. It produces drafts and analyses. People authorize allocations, certify repairs, and make safety decisions.
- A machine consumes cooling allowance. It does not magically move a particular household's water appointment whenever it answers a prompt. The cooling ledger and the city's allocation policy are separate, connected systems.
- Water units are a fictional balancing abstraction, not a claim about the real water use of a particular AI service.
- The isolated recycling connection, Loop B, really failed a safety inspection. Finding the old records does not make it safe. No ending instantly restores it.
- The clinic needs clerical and logistical support. The player never uses an AI result to diagnose a patient or certify equipment as safe.
- The story includes institutional neglect, threatened livelihoods, and implied offscreen harm. It does not need graphic violence or a surprise death to make a choice matter.
- There is no evil sentient AI reveal. Adults kept renewing an arrangement because each could name somebody it protected.

## The five recurring characters

| Character | Role and appearance direction | What they need | What they avoid admitting |
|---|---|---|---|
| Nami Pradana, 22 | Playable operator. Short dusty-pink hair, navy work jacket over cream clothing, cyan badge, ink-stained fingers. | A stable job and an honest account of what her work changes. Her own home is in Bay Ward. | She initially wants an accurate answer to absolve her of responsibility for its use. |
| Mira Adis, 25 | Maintenance technician. Ice-blue asymmetrical ponytail, charcoal utility trousers, white cropped work coat, amber tool clips. | A safe, paid inspection of Loop B and protection for the staff who sign it. | Her correct safety report became the justification for an unfair arrangement; she stopped following what happened next. |
| Raka Wisesa, 27 | Community kitchen organizer. Dark hair with a warm copper streak, olive apron, rolled sleeves, patched canvas bag. | Food distribution, usable water schedules, and representation for unregistered households. | He sometimes promises other people's unpaid labor because he is desperate to keep the kitchen open. |
| Sena Laras, 23 | Community radio editor and archivist. Lavender-black bob, pale-blue oversized shirt, yellow recorder strap, tired attentive eyes. | A public record people can challenge without exposing vulnerable witnesses. | She broadcast the old emergency notices and accepted the bureau's reassurance because checking them was difficult. |
| Dr. Intan Mahesa, 36 | Bureau director and civic systems scientist. Silver side braid, white and deep-blue long coat, plain brass pen. | Continuity for the clinic, repair teams, and residents already dependent on NAMI. | She signed the renewals and chose not to investigate who was missing from the demand register. |

All five foreground characters are adults. Families, clinic staff, vendors, and residents appear through these characters' requests, letters, and radio reports; they do not require extra full character sets in the first production scope.

No character is permanently the correct one. Mira can be protective and inflexible. Raka can be generous and coercive. Sena can be responsible and eager to redeem herself. Intan can be culpable and useful. Nami can be compassionate while choosing badly.

## How the story is played

There are **three authored requests per day, twenty-one total**, in a fixed dramatic order. Choices change what happens inside later scenes, which characters support a plan, and the ending. They do not create twenty-one separate story trees.

For each request:

1. The customer enters, submits a paper card, walks to a chair, and sits.
2. The card emerges from the intake conveyor. It travels to the pickup stop and gently lifts at its leading edge.
3. Nami picks it up. A portrait dialogue introduces the need. The customer remains seated in the world.
4. The player accepts the requested scope, negotiates the specific alternative written below, or declines.
5. Nami carries an accepted card to SPRING or TIDAL. A result is produced, collected, and brought to the customer's table.
6. The customer responds, stands, and leaves. The receipt records what was done and what remains unresolved.

Story dialogue and cutscenes pause the execution timer. Reading slowly must not cause a story failure. Time pressure applies while moving and processing, with an option to relax it. An unattended request can still be missed; its later consequences are explicit.

SPRING is suitable for bounded editing, sorting, and translation. TIDAL supports complex comparison and modeling. A higher-powered machine does not make a cruel instruction humane, and its output still needs human review.

Each request below gives two authored choices, except the final work order, which offers eligible operating plans or closure. Decline and missed delivery are always supported. **Narrative outcome flags apply on delivery, not when the player merely presses Accept.** Cooling water is charged immediately when processing starts and is not refunded for cancellation, timeout, or failed delivery. A promised but undelivered result counts as a broken promise.

SPRING refuses a full complex card before spending water and offers a return to the explicit scope negotiation. It never silently produces a corroborated-evidence or reviewed-plan flag. TIDAL can process a routine card, but costs more water and retains the same chosen narrative outcome. Before completion of a request that involves consent or commitments, its named human owner confirms the actual permissions or participating people; a generated form alone cannot establish their agreement.

## Presentation and animation plan

**Seated customers:** arrival, approach a seat, turn, sit down, seated waiting, receive result, stand, and exit. Sitting must align the character's hips and feet with a chair socket; the chair remains a separate object. Waiting reactions change subtly with the request: Raka's moving knee, Sena checking a recorder, Mira studying a diagram. Avoid a universal angry bounce whenever patience falls.

**The conveyor:** a submitted card appears at the upstream intake, advances along the belt, settles at a clearly marked pickup stop, and reacts when collected. A machine-ready indicator points to the result slot, not back to the intake. Text stays readable in the dialogue interface rather than being baked into tiny card art. One active request keeps the early implementation legible; queued characters must never steal the current request's seat or card.

**Portraits and splash art:** each main character receives an original full-body dialogue splash and a matching portrait set: neutral, slight relief, concern, anger, and guarded vulnerability. Use a consistent low-resolution pixel base with intentional clusters and nearest-neighbor enlargement. Preserve the supplied references' expressive faces, luminous blues, and readable silhouettes while creating this cast's own clothes, accessories, and identities. Keep full-body dialogue splashes separate from scenic cutscene illustrations.

**Still cutscenes:** three reusable illustrated locations are sufficient for the first production scope: the public tap outside, the bureau interior, and the hearing space. Provide oversized stills for slow pans and optional separated foreground layers. Prologue pans follow tap → chairs → conveyor → cooling line. Day four follows empty container → pipe → signed order. Endings revisit the same room through different signs, seating, light, and documents. Advance and Skip remain available; a skipped scene applies its mandatory story state exactly once.

**VFX priorities:** conveyor card arrival; pickup confirmation; restrained SPRING flow; heavier TIDAL coolant pulses; separate ready-to-collect and delivered feedback; low-reserve warning; small environmental changes such as a dimmed sign and condensation fading. A delivered administrative output should not trigger celebration while its client describes a loss. Use color, shape, and text together, plus a reduced-motion option. Sound effects are deferred.

**Asset review:** first approve Nami's design and one matched walking-and-sitting proof. Then approve the remaining cast and expressions before producing complete animation sheets. Generated sprite sheets are drafts until their dimensions, frame alignment, transparency, palette, and playback have been checked. Deliver each approved stage as a ZIP containing source images, import-ready exports, a contact sheet, and a manifest linking assets to these scene IDs.

## Prologue — A clean answer

Scene ID: PRO_01. About two minutes with dialogue advances. No animated cinematic required.

**Shot 1:** Hold on a sunlit public tap. A hand-lettered notice reads THURSDAY. Pan down to a queue's chalk marks on the pavement; nobody is standing on them now.

**Shot 2:** Pan up the bureau's blue-tiled interior, from empty chairs to the conveyor, then to a pipe entering the machine wall. The cooling indicator pulses. An empty kettle rests underneath it.

**Shot 3:** Nami's first dialogue splash appears. She is holding her new badge by its clip rather than wearing it.

**Nami:** Seven days. Same desk. Same hours.

**Intan:** The hearing is on the seventh. Until then, we keep the service useful.

**Nami:** And after?

**Intan:** That depends on what we can show them.

Mira kneels beside the intake belt. It moves, catches, then moves again.

**Mira:** If the card stops halfway, lift the corner. Don't pull the belt.

**Nami:** Is that in the handbook?

**Mira:** The handbook says it doesn't stop.

Raka enters with two contradictory notices. He submits the first card and sits. His knee keeps moving after the rest of him settles.

**Raka:** They moved our supply to Thursday.

**Nami:** The new notice says Thursday.

**Raka:** I can read it. Half the building can't. I need to know whether it's a mistake.

**Intan:** We can check the published schedule. Changing the allocation requires an appeal.

**Nami:** Then I should probably check both versions.

Control passes to the player at D01_R01. The first pickup, processing action, and seated delivery teach the actual loop.

## Day 1 — What an answer changes

Opening state: the room is bright and orderly. A water canister under Raka's chair is empty. The hearing is six nights away.

### D01_R01 — Which Thursday

Raka requests a readable, verified ration notice. Both choices use SPRING.

**Raka:** If I put another wrong time on that door, they won't come when the right one arrives.

**A — Publish the corrected notice.** Verify the current record and translate it into the building's requested languages. Set `NOTICE=current`. The queue knows when to arrive, but the old discrepancy is not filed for review.

**Raka, delivery:** It's clearer. It still says Thursday.

**Nami:** The allocation didn't change.

**Raka:** Put that on the receipt.

**B — File the discrepancy as an appeal.** Preserve both dated notices and request a written explanation. Set `NOTICE=appeal`. The discrepancy enters the record, but today's multilingual notice is not completed.

**Raka, delivery:** I'll read the old notice aloud tonight. Keep the crossed-out date on this copy.

**Decline or miss:** Raka distributes the conflicting notices himself. `NOTICE=unresolved`.

**Later callback, D04 opening:** A: residents queued on the correct day and still found insufficient supply. B: the appeal has an acknowledgement number but no answer. Unresolved: a resident lost a work shift waiting on the wrong morning. The ending keeps this consequence in Raka's receipt ledger.

### D01_R02 — A renewal with no address

Nami's own household renewal is returned through the bureau because Bay Ward's district code changed. Sena brings the envelope while collecting public notices. Both choices use SPRING.

**Sena:** Yours was on top. I didn't look inside.

**Nami:** You read the red stamp.

**Sena:** Everyone can read the red stamp.

**A — Resubmit the household renewal.** Set `HOME=renewed`. Nami's mother keeps her existing provisional registration, but the case does not challenge the wider problem.

**Nami, delivery:** One address corrected. I wish that sounded smaller.

**B — Attach the case to a collective correction request.** Set `HOME=collective`. The pattern is documented, but her household misses this week's individual processing window.

**Sena, delivery:** I can deliver it. I can't promise your mother will thank you for the example.

**Decline or miss:** `HOME=late`; the household renewal is delayed without joining the collective record.

**Later callback, D05 opening:** Nami receives a short message: renewed—“The paper arrived. Still waiting for the tap.” Collective—“I understand why. Tell me when I can stop understanding.” Late—“They told me to ask your office.” These are character stakes, not a hidden route prerequisite.

### D01_R03 — The clinic's three days

Intan requests a forecast of the clinic's cleaning and supply deliveries, for review by its facilities supervisor. This is a complex job.

**Intan:** They asked for seven days. I only trust the delivery records for three.

**Nami:** Then why does the form say seven?

**Intan:** Because uncertainty doesn't fit in that field.

**A — Model three days with explicit uncertainty. TIDAL.** Set `CLINIC=verified`. The facilities supervisor can plan essential logistics; later disruptions are still possible.

**Intan, delivery:** I'll sign the assumptions, too.

**B — Produce a one-day stock list. SPRING.** Set `CLINIC=short`. Today's handoff improves, but tomorrow's planning remains manual. This does not satisfy the later compact's multi-day clinic commitment.

**Intan, delivery:** Useful until morning. After that, somebody has to do the rest.

**Decline or miss:** `CLINIC=manual`; clinic staff use their existing paper process and work overtime.

**Night scene:** Nami writes a fourth line on the standard receipt: **WHAT THIS CHANGES**. She writes “Allocation unchanged” under the first request. The camera holds on the empty kettle.

## Day 2 — The price of continuity

**Mira:** The clean supply line is warmer than it should be.

**Intan:** Is it unsafe?

**Mira:** That's a different question from whether it can keep running.

### D02_R01 — Keep the kitchen open

Raka needs a timetable for the kitchen and nearby food stalls to share an existing cold room. Both choices use SPRING; neither certifies equipment safety.

**Raka:** Four stalls, one cold room. If they all switch on at dawn, nobody keeps anything cold.

**A — Make a shared access timetable.** Set `KITCHEN=shared`. Vendors must accept inconvenient time slots, but there is a workable critical-service commitment for the compact.

**Raka, delivery:** They'll argue over the first slot. At least they'll be arguing over a slot.

**B — Make a reduced-service menu and distribution list.** Set `KITCHEN=reduced`. Fewer meals are offered, but Raka can stop promising food he cannot keep safely. It counts as an honest reduced critical-service commitment.

**Raka, delivery:** I'll tell the people at the end of the queue before they wait.

**Decline or miss:** `KITCHEN=unplanned`; vendors keep the current inefficient arrangement and lose additional stock.

**Later callback, D04:** The kitchen closes for one evening under the existing city allocation in every route. Shared saves more stock; reduced avoids some wasted journeys; unplanned adds debt. None prevents the closure. Raka says, “It helped. I'm telling you it helped. I'm also telling you we couldn't open.”

### D02_R02 — The inspection nobody funds

Mira wants an accurate inspection request for Loop B. Both choices use SPRING.

**Mira:** The old failure was real. So is the line on the budget where the next inspection should be.

**A — Request a paid inspection and a protected shutdown window.** Set `INSPECTION=booked`. A qualified team's visit is reserved, subject to the later plan and resources. No repair is yet authorized.

**Mira, delivery:** Thank you for leaving the price in.

**B — Request records review before an on-site visit.** Set `INSPECTION=desk`. This avoids immediately committing workers to a shutdown, but the physical inspection moves behind other sites.

**Mira, delivery:** Safer than pretending we can open it. Slower than finding out.

**Decline or miss:** `INSPECTION=none`; the old isolation remains and staff cannot promise a visit.

**Later callback, D05_R03:** A arrives with a real appointment; B with a desk reviewer and a later possible visit; none with no team. This affects the repair timetable in the ending, even if a safe paper plan is completed later.

### D02_R03 — Two meters, one total

Sena asks to compare the bureau's aggregate intake record with the district's published demand figures.

**Sena:** I broadcast the total every morning. I have never asked what was added together.

**A — Reconcile the dated meter records. TIDAL.** Set evidence `E1=corroborated`. The discrepancy is supported by two sources; it does not yet prove who caused it.

**Sena, delivery:** That's something I can ask them to explain.

**B — Prepare questions from the public totals. SPRING.** Set `E1=unverified`. Sena can challenge the figures, but cannot describe the mismatch as established fact.

**Sena, delivery:** Questions, then. I'll resist the headline.

**Decline or miss:** `E1=missing`. Sena's broadcast repeats the public total with a note that it remains unverified.

**Night scene:** A thin maintenance diagram appears under the terminal light. “TEMPORARY ISOLATION” has an old date. Mira turns it face down before leaving; if asked, she says, “Tomorrow. I want to be here when you read it.”

## Day 3 — Who is missing

### D03_R01 — The names behind the numbers

Raka brings testimony from homes without individual meters. Both choices use SPRING.

**Raka:** I promised them the office would finally see their names.

**Nami:** Did you ask where those names would go?

**A — Create a consent-separated case register.** Set `RECORD=protected`, `CONSENT=explicit`. Public statements and confidential contact details are stored separately; residents choose what can be disclosed.

**Raka, delivery:** Some said no. I kept wanting to explain why they shouldn't.

**B — Create an anonymous household count.** Set `RECORD=aggregate`, `CONSENT=anonymous`. It documents scale without identifying witnesses, but individual claims remain harder to substantiate.

**Raka, delivery:** They can count us now. Whether they will believe us is another matter.

**Decline or miss:** `RECORD=missing`. Raka retains his handwritten list outside the bureau. Its safe custody and consent are not assumed.

**Later callback:** Protected records support witness-safe public disclosure and a supervised audit. Aggregate records support an audit but not a public evidentiary package on their own. The game never offers exposing private addresses as an efficient “social value” bonus.

### D03_R02 — A voice for an empty chair

Sena requests a readable transcript of a recording made by a retired tap attendant before he moved away. Residents want it for their final meeting at a closing neighborhood hall. Both choices use SPRING.

**Sena:** It isn't evidence. I know how that sounds today.

**Nami:** What is it?

**Sena:** Somebody saying the street names properly.

**A — Transcribe the full recording.** Set `VOICE=kept`. Sena completes a promise to the residents. This strengthens her trust and changes her ending scene, but unlocks no policy route.

**Sena, delivery:** You left the pauses in.

**B — Prepare a shorter printed reading.** Set `VOICE=reading`. The reading fits the hall's limited final meeting slot and leaves time for residents to speak. It is available to people who cannot hear the recording clearly, but some personal digressions are lost. A resident later asks for a missing joke.

**Sena, delivery:** I'll tell them who cut it. Me. Not the machine.

**Decline or miss:** `VOICE=absent`. Sena reads from memory and gets one street name wrong.

**Later callback, ending:** This chair and recording recur. Its absence is not a punishment cutscene; it is one thing the player chose not to spend water on. Personal comfort is a legitimate need even when it does not help an investigation.

### D03_R03 — Twelve days, renewed

Mira requests reconstruction of the emergency order's renewal history.

**Mira:** My report says the return line failed. It doesn't say whose water we should take instead.

**A — Cross-check the signed renewals against the inspection dates. TIDAL.** Set `E2=corroborated`. Intan's repeated signature is verified; the original safety failure is preserved in context.

**Mira, delivery:** Leave my signature on the first report. This didn't happen without me.

**B — Assemble the available orders without resolving the gaps. SPRING.** Set `E2=unverified`. The chronology raises questions but contains unexplained intervals.

**Mira, delivery:** Mark the gaps. Don't let a neat line pretend we know.

**Decline or miss:** `E2=missing`. Mira keeps her own report, and the office has no checked renewal chain.

**Night scene:** Nami discovers the original order was for twelve days. A later renewal describes the bureau as “normal operations.” She places the two pages beside each other and leaves the desk light on.

## Day 4 — Temporary

### D04_R01 — An appeal that fits the form

Raka needs a submission for the allocation hearing. Both choices use SPRING.

**Raka:** There are six lines for circumstances. We have six buildings.

**A — Submit a representative household appeal.** Set `APPEAL=households`. The hearing receives the disputed exclusions, with references to the consent register if one exists. Without that register, the submission explicitly says testimony is still pending.

**Raka, delivery:** They stamped it received. I won't call that heard.

**B — Submit a narrowly scoped kitchen-service appeal.** Set `APPEAL=kitchen`. It may obtain quicker attention for food distribution but leaves household registration outside its scope. Counts as the compact's alternative critical-service commitment.

**Raka, delivery:** The kitchen is people, too. I know who I left out of this version.

**Decline or miss:** `APPEAL=late`; the office misses its scheduled submission slot. Residents can still attend the hearing, but their material has no advance review.

### D04_R02 — Whose story can go on air

Sena asks how to prepare witness testimony. Both choices use SPRING.

**Sena:** One woman wants her name read out. Her neighbor asked me to forget I met her. They are describing the same pipe.

**A — Make a witness-approved public extract.** Set `WITNESSES=ready` only if `RECORD=protected`; otherwise `WITNESSES=pending`. Each participant approves their own excerpt. Unapproved details stay out.

**Sena, delivery if ready:** The first speaker changed one word. It was the word I'd built the headline around.

**Sena, delivery if pending:** I have the form. I don't have permission. I won't pretend they're the same.

**B — Prepare a closed-session testimony packet.** Set `WITNESSES=closed`. Residents can speak to the designated reviewer without committing to a broadcast. It supports the compact, while the wider public cannot yet examine their accounts.

**Sena, delivery:** I'll tell them exactly who is allowed to open it.

**Decline or miss:** `WITNESSES=unprepared`. No ready-to-release testimony is fabricated later.

### D04_R03 — The column that wasn't there

Intan requests a model of demand including unregistered households. This is the story's central confrontation.

**Intan:** I want to know what happens if we include the disputed count.

**Nami:** It isn't a disputed count to the people standing in it.

**A — Recalculate demand with stated uncertainty and source comparisons. TIDAL.** Set `E3=corroborated`. The burden omitted from the old model becomes defensible evidence, with uncertainty shown.

**B — Produce a provisional missing-household estimate. SPRING.** Set `E3=unverified`. The scale is visible, but it cannot carry a formal accusation as if audited.

**Decline or miss:** `E3=missing`. Intan still acknowledges the exclusion in the confrontation; the player's understanding is not held hostage to a paid request. The public case simply lacks the checked calculation.

### D04_SCENE — The renewal

Pan from the empty kitchen container to the machine intake pipe. All five characters are in the room. Use dialogue portraits; change expressions rather than animating bodies through every line.

**Nami:** These homes are on the street map. They're not in the demand register.

**Intan:** The order required verified demand.

**Raka:** So an unregistered home needs no water.

**Intan:** That isn't what it says.

**Nami:** It's what the calculation does.

**Mira:** Loop B stays shut. It failed inspection. I signed that decision. I would sign it again.

**Nami:** And until it passes, we cool the machines from the clean line.

**Intan:** Yes.

**Nami:** The first order lasted twelve days.

**Intan:** There have been renewals.

If E2 is corroborated: **Nami:** Your signature. Every month.

Otherwise: **Nami:** I haven't checked the whole chain. Did you keep signing?

**Intan:** Yes. The clinic used our schedules. The repair teams used our records. I could name who would lose something if I stopped.

**Raka:** Could you name who lost something when you didn't?

Hold on Intan's portrait. Do not add an evil expression or musical villain cue.

**Intan:** I accepted the district's figures.

**Nami:** You accepted who was missing.

**Sena:** I read your notices on air. I called them temporary.

**Mira:** I proved a pipe was unsafe. I didn't prove this was fair.

**Intan:** Knowing that doesn't give us another pipe.

**Nami:** No. It changes what we're allowed to call normal.

Night image: Raka removes the kitchen's OPEN sign. The bureau's cooling light remains on. There is no new gameplay decision here; earlier kitchen choices determine the material loss described in his message.

## Day 5 — What we promise

Nami's household message reflects D01_R02. The room is still visually attractive, but one visitor chair has ration notices stacked on it. Empty space replaces decoration as the pressure rises.

### D05_R01 — A signature has a body

Mira requests terms for staff who will conduct the inspection and any later repair. Both choices use SPRING.

**Mira:** When a plan says available personnel, it means somebody who hasn't gone home yet.

**A — Write a paid staff charter with a right to stop unsafe work.** Mira reviews it with named staff and returns their actual confirmations in the delivery dialogue; then set `STAFF=pledged`. Staff support is bounded by their confirmed hours and limits. Labor cost reduces how much work the eventual plan can promise.

**Mira, delivery:** These are the people who agreed. The right to stop stays.

**B — Write a small inspection-only agreement.** Set `STAFF=limited`. It is deliverable under current management and fits a restricted compact; it does not provide the broader public transition team.

**Mira, delivery:** One visit. One report. Don't turn it into a promise to save the city.

**Decline or miss:** `STAFF=uncommitted`. No ending assumes free volunteer engineers.

### D05_R02 — Before the headline

Sena and Intan each offer a different accountable path. Both paperwork choices use SPRING. This is the explicit route commitment, not a secret point award.

**Sena:** If we wait for a safe moment to release it, whose definition of safe do we use?

**Intan:** If the funding stops tomorrow, whose work do we cancel first?

**A — Commit to a witness-safe public release before the hearing.** Set `MANDATE=public`. Sena announces that verified records will be made available. The office must now fulfill that promise; her broadcast is not itself proof.

**Sena, delivery:** I'll announce the date. Not the conclusion.

**B — Commit to an independent supervised audit with restricted interim service.** Set `MANDATE=compact`. Intan accepts an outside reviewer and a published audit deadline. Initial testimony remains in controlled custody.

**Intan, delivery:** Put the deadline above my signature.

**Decline or miss:** `MANDATE=none`. Neither coalition can claim Nami's commitment. A later closure can be responsible, but day seven cannot retroactively supply days of organizing.

### D05_R03 — A plan is not permission

Mira requests a conservative plan for inspecting Loop B while protecting the clean line.

**Mira:** I want every condition that makes us stop written larger than the part that says proceed.

**A — Model a supervised inspection and phased fallback. TIDAL.** Set `SAFE_PLAN=ready`. Mira checks and signs the assumptions. This enables either operating ending; actual reconnection awaits future physical inspection.

**Mira, delivery:** This tells us how to learn whether it can work. That's enough for a plan.

**B — Prepare an isolation checklist only. SPRING.** Set `SAFE_PLAN=isolation`. It supports a safe closure and continued physical isolation, but cannot justify either new operating arrangement.

**Mira, delivery:** We can shut it safely. I won't sell that as a reopening date.

**Decline or miss:** `SAFE_PLAN=missing`; the existing emergency shutdown procedure remains available, but there is no reviewed transition plan.

**Night scene:** The promise board now has names beside its tasks. If Nami promised public release, Sena checks the date twice. If she chose the compact, Intan sends the signed audit agreement to the external reviewer. With neither, Sena leaves the release date blank. Separately, pledged staff keep their signed charter on the board; limited staff keep their inspection-only terms; uncommitted staff have no invented signatures.

## Day 6 — People are not capacity

### D06_R01 — The volunteer list

Raka requests a neighborhood participation schedule. Both choices use SPRING.

**Raka:** I wrote down everyone who said they'd help.

**Nami:** Did they say what they could afford to miss?

**A — Confirm opt-in shifts, meals, transport, and childcare limits.** Set `NEIGHBORHOOD=pledged`. Fewer hours remain on paper, but a real neighborhood coalition exists for a public transition.

**Raka, delivery:** We lost half the hours. We kept the people.

**B — Plan one neighborhood representative and a small liaison desk.** Set `NEIGHBORHOOD=limited`. This is easier to sustain while the bureau remains under restricted management, but is insufficient for the public transition's coordination work.

**Raka, delivery:** I'll stop calling it the neighborhood's decision. It's a delegation.

**Decline or miss:** `NEIGHBORHOOD=uncommitted`; willing people are not treated as an unpaid workforce.

### D06_R02 — The last bus to the hearing

Sena brings requests for transport accommodations. Both choices use SPRING.

**Sena:** The hearing is public. The bus fare isn't.

**A — Coordinate accessible transport and timed attendance.** Set `ACCESS=in_person`. More residents can attend, but seats are limited and Sena must explain who cannot be included.

**Sena, delivery:** I'll call the people without seats first.

**B — Arrange a local listening point and written submissions.** Set `ACCESS=remote`. Residents can follow and respond from the ward, but they cannot directly challenge a speaker in the room.

**Sena, delivery:** They'll hear us. Getting their answers back will take longer.

**Decline or miss:** `ACCESS=patchy`. The hearing remains formally public, with uneven practical access. This changes the final scene's audience and who feels represented, not the existence of the hearing itself.

### D06_R03 — Who works on paper tomorrow

Intan requests a realistic service transition model. It must include the clinic, kitchen, staff, and the remaining cooling allowance.

**Intan:** I used to fill the empty places with capacity we might receive.

**Nami:** And now?

**Intan:** Leave them empty.

**A — Model a restricted, reviewed service plan with named fallback owners. TIDAL.** Set `TRANSITION=ready`. Humans agree who will do work manually and which services must stop. If `CLINIC=verified`, the clinic supervisor provides updated records through the earlier established checking process; the transition includes a fresh three-day handoff forecast beginning after the hearing. Otherwise it includes a manual clinic handoff, not a retroactively fulfilled clinic promise. Both operating endings need this plan.

**Intan, delivery:** There are people on this page who will hate it. At least we know who to tell.

**B — Prepare a shutdown and case-transfer inventory. SPRING.** Set `TRANSITION=closure`. The bureau can close in an organized way; this does not also provide a workable operating plan.

**Intan, delivery:** I'll call the clinic myself. They shouldn't learn this from a locked door.

**Decline or miss:** `TRANSITION=missing`. Existing services have no coordinated transfer plan.

**Night scene:** Nami turns off one desk lamp. The cooling light remains. The ledger shows the reserve needed for each proposed ending and what is actually left. It names unfulfilled promises without labeling the player good or bad.

## Day 7 — What remains open

### D07_R01 — The notice before the door

Mira needs a final service notice. Both choices use SPRING.

**Mira:** People can forgive a changed date. It's harder when they can't change their shift.

**A — Publish a provisional notice now with a staffed update contact.** Set `NOTICE_FINAL=early`. More households can prepare, but some make arrangements for a timetable that may change after the hearing.

**Mira, delivery:** Make the word provisional readable. It isn't a footnote.

**B — Prepare a precise notice to release immediately after the hearing.** Set `NOTICE_FINAL=confirmed`. It is more dependable, but arrives too late for some people with inflexible work.

**Mira, delivery:** We owe the people who can't move their plans an explanation.

**Decline or miss:** `NOTICE_FINAL=absent`; a resident reaches the bureau without knowing its status. That resident is acknowledged in the ending rather than used as a sudden failure trigger.

### D07_R02 — The copy that leaves the room

Sena brings the final records package. Both choices use SPRING.

**Sena:** A file can be true and still be kept where nobody can use it.

**A — Release the corroborated, consent-cleared public package.** Set `FILING=public_ready` only with all three corroborated evidence links, protected records, ready witnesses, and the earlier public mandate. Otherwise publish only a clearly labeled account of what is and is not established; set `FILING=public_incomplete`.

**Sena, ready:** It's outside our office now. Someone can prove us wrong without asking our permission.

**Sena, incomplete:** I won't call a gap a discovery. The gap stays visible.

**B — Lodge originals with the independent reviewer and publish the audit deadline.** With nonmissing records and the earlier compact mandate, set `FILING=audit_ready`; otherwise `FILING=unmandated`. Witness permissions remain binding.

**Intan, ready:** The reviewer keeps the originals. I keep a copy and a deadline.

**Decline or miss:** `FILING=not_filed`. Knowing the truth and making an accountable record remain different accomplishments.

### D07_R03 — The final work order

The five attend the hearing through portraits and a still background. The machine task is preparation of the agreed final service work order, not an AI deciding the city government's vote.

**Raka:** Before we start, which promises on that board are still real?

The interface shows the fulfilled commitments, missing prerequisites, and **projected water after this job**. The player chooses an eligible operating proposal or closure. Ineligible proposals remain readable with their missing requirements; they cannot be unlocked by choosing a flattering dialogue line.

**A — Submit the public trusteeship proposal. TIDAL.** Available only if the Public Reckoning conditions below can be met after spending the water. Nami, not the machine, signs the submission; the hearing accepts the previously assembled coalition.

**B — Submit the restricted-service compact. TIDAL.** Available only if the Emergency Compact conditions below can be met after spending the water. Intan signs under the outside reviewer's authority.

**C — Decline a new operating mandate and hand over the remaining cases. No final computation.** Leads to The Locked Gates. Prepared closure uses the earlier transfer work; missing preparation produces an imposed, disordered handover. No free service plan is created by selecting closure.

**Missed delivery:** No new operating mandate is issued; The Locked Gates follows, using the preparation actually completed.

**Nami:** I can't promise that nobody loses something.

**Mira:** Promise that we name it.

**Sena:** And that the name stays on the record.

## The endings

### E01 — A Public Reckoning

Requirements: public mandate on D05_R02; E1, E2, E3 corroborated; protected records; ready witnesses; pledged staff; pledged neighborhood; reviewed safe plan; reviewed transition; ready public filing; final public submission delivered; at least 20 water remaining after that final job.

The hearing transfers the bureau to temporary civic trustees. Intan is removed from unilateral allocation authority and faces an inquiry. The clinic loses some automated support while staff and residents coordinate a reduced service. Physical inspection of Loop B begins only on the appointment the player actually secured. Reconnection is not shown as accomplished.

**Shot:** The NORMAL OPERATIONS sign is removed. The chairs are arranged around a table instead of facing the counter. Empty seats remain for people who could not attend.

**Intan:** They're suspending my authority before the inquiry finishes.

**Sena:** The inquiry is about what you did with it. It isn't permission to keep it.

**Raka:** The district reopened the register.

**Mira:** I checked Bay Ward this morning. The missing buildings still need to be entered.

**Nami:** Leave that on the board.

If clinic work was verified: **Intan:** The clinic has three days of checked schedules. After that, the supervisor takes over by hand.

Otherwise: **Intan:** The clinic staff are already working overtime. This doesn't give those hours back.

**Raka:** And if the inspection fails?

**Mira:** We stop. We report it. We don't ask somebody to sign that it worked.

**Nami:** Then tomorrow's first request is still a correction.

**Cost that remains:** Some requests were denied, narrowed, or left late to preserve the reserve. Their specific consequences appear, not an invented universal sacrifice. The kitchen's lost evening and the years of exclusion remain unrepaired. Accountability begins; water does not miraculously return.

Final receipt: **Work performed: opened the record. Problem status: unresolved.**

### E02 — The Emergency Compact

Requirements: compact mandate on D05_R02; protected or aggregate records preserved; verified clinic forecast; a completed shared/reduced kitchen plan or kitchen-service appeal; reviewed safe plan; reviewed transition; ready audit filing; final compact submission delivered; at least 10 water remaining after the final job.

The bureau remains open under a smaller service schedule, an independent reviewer, and a public audit deadline. Intan keeps an operational role without sole authority. More immediate services can be completed than in the public-transition route, but if the final reserve is below 20 the ward's recommended emergency margin is still unmet. Residents are asked to trust a process that has already failed them.

**Shot:** A new RESTRICTED SERVICE board replaces the old sign. Intan's office door remains open. A second person's signature is required beside hers.

**Intan:** We can keep this schedule.

**Raka:** For how long?

**Intan:** Seven days. Then the reviewer can stop it.

**Raka:** Your old order had an end date, too.

**Nami:** This time the originals aren't in your office.

**Sena:** I'll read the deadline every morning. On the morning after it passes, too.

If reserve is 10–19: **Mira:** We have enough for the compact. We do not have the ward's emergency margin. Put both numbers on the sign.

Otherwise: **Mira:** The reserve is intact. That still isn't a new supply line.

**Raka:** Don't mark the appeal completed.

**Nami:** I haven't.

**Cost that remains:** Records initially stay with a reviewer rather than in public examination. Some residents remain underrepresented, even where clinic and kitchen work continue. This ending protects continuity without claiming that oversight has already become justice.

Final receipt: **Work performed: continued restricted service. Next review: seven days.**

### E03 — The Locked Gates

Reached by chosen closure, failure to deliver an eligible final operating plan, or insufficient prerequisites for either coalition. A nonzero reserve is transferred through the city's existing supervised allocation process; the game does not claim every unit becomes drinkable household water one for one.

Prepared variant: a closure transition was completed. Cases have owners, residents receive whichever notice was actually prepared, staff secure the records, and the isolated line stays isolated.

Imposed variant: missing transfer work produces queues at a closed door and unanswered case numbers. Some clients keep their documents but lose the people who helped interpret them.

**Shot:** The cooling indicator goes dark. Through the window, street light becomes the brightest thing in the room. Nami takes down the intake sign.

**Raka:** The district says the protected allocation is released.

**Mira:** I'll check the ward meter tomorrow. Then we can tell them what arrived.

**Sena:** Everything sounds like that now.

**Intan:** The clinic asked who to call tomorrow.

If prepared: **Nami:** The names are on the transfer sheet. I checked that they know.

If imposed: **Nami:** I don't have a name to give them.

**Intan:** Then don't print one.

Nami places the remaining receipts in a box, keeping the unresolved cases on top.

**Nami:** Closing the counter doesn't close what we owe.

**Cost that remains:** The bureau stops drawing its operating allocation, but people lose useful services and staff lose work. Prepared closure is a legitimate decision; imposed closure is not cosmetically rewritten into a clean victory.

Final receipt: **Work performed: service ended. Open cases: transferred / unassigned.**

### E00 — Before the hearing

Early shutdown variant when usable cooling water reaches zero before the final work order is completed. Machines stop safely. This is not an explosion, a death reveal, or an automatic riot.

**Mira:** Hands off the intake. Let it finish shutting down.

**Nami:** There's still a card inside.

**Mira:** There are people outside. Start with them.

The player takes one final walk to the occupied table. The client receives an honest cancellation. The story uses The Locked Gates' prepared aftermath if a closure transfer was already delivered; otherwise it uses the imposed aftermath. It preserves records already filed and names the promises left unfinished. Earlier real work is not erased.

## How every prompt survives into the ending

Every request receives one outcome record: choice delivered, declined, or promised but unresolved. Every record stores the actual water spent, scope, owner, and its consequence key. Simple personal requests matter through named callbacks and character epilogues even when they do not unlock a governing coalition.

The ending presentation has three parts:

1. The shared ending scene above.
2. Five short character epilogues, assembled from the governing outcome and each person's recorded consequences.
3. A readable receipt ledger for all twenty-one requests: what was requested, what was provided, what was not resolved, and the later consequence. Missing requests after early shutdown say “not reached”; they do not invent a choice.

Examples of epilogue lines:

- Nami / household renewed: “Her mother's registration remains provisional. The renewal is filed under a name the city recognizes.”
- Nami / collective correction: “Her own household waited longer while she used its case to challenge the register. Her mother keeps the appeal number by the door.”
- Raka / kitchen reduced: “He serves fewer meals and tells people before they queue. The kitchen's debt has not disappeared.”
- Mira / inspection booked: “The appointment is real. She arrives with a paid team and a form that still permits them to stop.”
- Mira / no appointment: “The plan exists. Loop B stays locked while she looks for a team that can actually attend.”
- Sena / full recording: “At the meeting, the old attendant says every street name correctly. For two minutes, nobody speaks over him.”
- Sena / recording absent: “She reads the street names from memory. Afterward, a resident corrects one. She writes it down.”
- Intan / public reckoning: “Her signatures are part of a record she no longer controls.”
- Intan / compact: “She returns to work beneath the review date. A second signature follows every allocation decision.”

Prioritize the personal callback promised by a scene, then a broken delivery promise, then the governing outcome. The ledger always retains the remaining facts; a short epilogue never claims to cover every choice.

## Provisional balance and route checks

These numbers define a first balancing hypothesis for the future revamp. They have not been playtested and are different from the current executable.

- Start with 100 usable cooling units. Add 10 at dawn on days 2–7, with storage capped at 100. Maximum available over a run is therefore 160, and overflow can reduce that amount.
- SPRING costs 5; TIDAL costs 12. Proposed processing times are 4 and 8 seconds.
- Fourteen routine requests can use SPRING; seven full complex requests use TIDAL, including the final operating work order.
- Fulfilling every full request costs 14 × 5 + 7 × 12 = 154, leaving only 6 if no recharge overflows. It cannot support either proposed operating ending's reserve requirement.
- A narrower alternative to a complex request costs 5 but cannot silently count as the full evidence, clinic, safety, or transition result. The consequence is shown before acceptance.
- Using TIDAL on every request would require 252 units. More computation is not automatically better service.

Feasibility examples, assuming successful delivery and no overflow:

| Route | Earlier choices required | Sacrificed routine requests | Spend and final reserve |
|---|---|---|---|
| Public Reckoning | Full evidence on D02_R03, D03_R03, D04_R03; protected D03_R01; public witnesses D04_R02; pledged staff D05_R01; public mandate D05_R02; safe plan D05_R03; neighborhood pledge D06_R01; full transition D06_R03; public filing D07_R02; public final work order | Decline D01_R02, D03_R02, D06_R02. These cost Nami's timely renewal, the complete recording, and organized hearing access. | 139 spent, 21 remain. |
| Emergency Compact | Verified clinic D01_R03; kitchen plan D02_R01; preserved register D03_R01; compact mandate D05_R02; safe plan D05_R03; full transition D06_R03; audit filing D07_R02; compact final work order | Decline D03_R02 and D06_R02. Other work may still be done; the original public-evidence checks are not required by this route. | 144 spent, 16 remain. |
| Prepared closure | Complete D06_R03's closure inventory; optionally the isolation checklist and service notice; choose closure instead of the final computation. | Determined by the player's actual run. | No operating threshold; remaining resources and completed cases are preserved. |

The first two examples demonstrate attainable branches, not ideal moral solutions. Other narrower choices can preserve water while changing which prerequisites and promises survive. Before implementation, simulate recharge order and failure paths against the actual authored data; these arithmetic examples are design checks, not Unity test results.

## Review stages

1. **Story and gameplay:** review this draft's premise, cast, request dilemmas, endings, and service loop. Revise here before producing assets.
2. **Visual direction and one character:** approve Nami's original design, dialogue portrait expressions, full-body splash, and a small walk-and-sit animation proof in the room.
3. **Production assets:** create the remaining cast, matched seated animations, conveyor pieces, still cutscene layers, and the prioritized VFX. Check consistency and frame registration before import. SFX remains deferred.
4. **Unity first-day slice:** implement only the prologue and day one with real sitting, pickup, dialogue, delivery, consequences, and a usable save. Review the feel before expanding.
5. **Full revamp:** implement the remaining days, hearing, branching endings, epilogues, settings, and full route validation.

Stage 1 ends here. The proposed story, character designs, and balance are not approved merely because they have been written.
