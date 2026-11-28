# Technical Specification: Burn It

**Version:** 1.1 (MVP)  
**Product:** Burn It  
**Platform:** Mobile-first Progressive Web Application (PWA)  
**Status:** Updated technical specification  
**Date:** October 11, 2026

---

# 1. Product Overview

## 1.1. Purpose

Burn It is a privacy-first application that allows users to express their thoughts, fears, frustrations, regrets, and unsent messages by writing a virtual letter and symbolically burning it.

The central concept is:

**Write it. Burn it. Let it go.**

Unlike conventional journaling applications, Burn It does not maintain a permanent archive. It offers a temporary environment where users can express personal thoughts and intentionally release them.

Burn It is not a medical application or a substitute for professional psychological care.

## 1.2. Target Audience

The primary audience consists of people aged approximately 18–30 who:

- Experience overthinking or recurring unwanted thoughts.
- Want to express emotions privately.
- Experience stress related to studies, work, or relationships.
- Wish to symbolically release difficult experiences.
- Prefer temporary writing over permanent journaling.

## 1.3. Product Principles

1. **Privacy:** Letter contents must remain on the user's device.
2. **Simplicity:** The main experience must require minimal interaction.
3. **User autonomy:** Users control their writing and decide when to burn it.
4. **No registration:** The application must work anonymously.
5. **Accessibility:** All essential interactions must have accessible alternatives.
6. **Minimal engagement pressure:** The product must not use streaks or other mechanisms that pressure users to return.

## 1.4. Primary User Scenario

1. The user opens Burn It.
2. The welcome screen appears.
3. The user selects "Write a letter".
4. The letter editor opens.
5. The user writes or pastes their thoughts.
6. The user selects "Burn it".
7. A confirmation dialog appears.
8. The user confirms by selecting "Light the match".
9. The original letter content is immediately cleared from application state.
10. A burning animation uses a sanitized visual representation of the letter.
11. The application displays the completion screen.
12. The user can optionally report how they feel.
13. The user may write another letter or leave.

After initial caching, the core experience must work offline.

---

# 2. Functional Requirements

Priority definitions:

- **MUST:** Required for MVP release.
- **SHOULD:** Desirable but not release-blocking.
- **COULD:** Optional future enhancement.

## 2.1. Application Entry

### FR-01: Welcome Screen — MUST

The application must display:

- Burn It name and logo.
- A minimal flame illustration.
- Main message: "Some thoughts aren't meant to stay."
- Supporting text: "A private place for everything you need to let go."
- Primary action: "Write a letter".
- Settings button.

**Acceptance criteria:**
- Users can access the letter editor with one primary action.
- Registration and onboarding are not required.
- The welcome screen works on mobile and desktop devices.

## 2.2. Letter Editor

### FR-02: Letter Creation and Editing — MUST

The application must provide a multiline text editor styled as a physical letter.

Users must be able to:

- Enter text.
- Delete text.
- Select, copy, cut, and paste text.
- Use Unicode characters and line breaks.
- Edit their letter before burning.
- Scroll through long letters.

The placeholder must display:

"Write whatever you need to let go..."

No title, recipient, or category is required.

### FR-03: Temporary Letter Storage — MUST

Letter contents must be held in application memory only.

Requirements:

- Do not store letter contents in localStorage.
- Do not store letter contents in IndexedDB.
- Do not store letter contents in cookies.
- Do not upload letters to a server.
- Do not include letter contents in application logs or analytics.
- Do not automatically save unfinished drafts.

Reloading or closing the application may permanently lose the unfinished letter.

The interface must clearly disclose this behavior.

### FR-04: Letter Validation and Size Limit — MUST

The editor must enforce a maximum of **20,000 Unicode code points** per letter.

Requirements:

- The limit must apply to typed and pasted content.
- When an insertion would exceed the limit, the application must reject that insertion without silently truncating it.
- The existing valid text must remain intact.
- The user must receive an accessible warning indicating the size limit.
- Unicode code points must be counted consistently, including emoji and non-Latin characters.
- The "Burn it" button must remain disabled when the letter is empty or contains only whitespace.

The 20,000-character threshold is an initial engineering constraint and may be adjusted following performance testing.

### FR-05: Burn Request — MUST

The editor must provide a primary button labeled "Burn it".

Selecting this button must open a confirmation dialog.

The letter must not be deleted at this stage.

## 2.3. Burn Confirmation

### FR-06: Explicit Confirmation — MUST

The confirmation dialog must display:

**Title:** Ready to let it go?

**Description:** Once you burn this letter, you won't be able to get it back.

Actions:

- "Light the match".
- "Keep writing".

Requirements:

- Burning must require explicit confirmation.
- Selecting "Keep writing" returns to the editor with the existing text unchanged.
- Escape closes the dialog without burning.
- Keyboard focus must remain properly managed within the dialog.

## 2.4. Burning Experience

### FR-07: Burning Ritual — MUST

After the user confirms burning:

1. Immediately clear the original letter content from application state.
2. Ensure that the real letter content is no longer rendered.
3. Display a sanitized visual representation of paper.
4. Start the burning animation.
5. Animate the paper becoming charred, fragmented, and disappearing.
6. Display glowing embers or fading ash.
7. Transition to the completion screen.

The animation must not retain a duplicate of the original letter text.

Decorative lines or abstract marks may be used to suggest writing.

### FR-08: Burning Interaction — SHOULD

The burning experience should simulate ignition using a virtual match or flame.

Requirements:

- Users may interact through touch, mouse, or keyboard.
- A button-based alternative must always be available.
- Gesture-only interaction is prohibited.

For the MVP, the explicit "Light the match" confirmation action is sufficient to initiate the animation.

### FR-09: Application State Management — MUST

The application must separate letter data from UI presentation.

**Letter phases:**
- EMPTY
- DRAFT
- CONFIRMING

**UI phases:**
- WELCOME
- EDITOR
- BURNING
- COMPLETION
- SETTINGS

Letter phases describe the editable letter state.

UI phases describe the screen currently displayed.

Requirements:

- EMPTY means there is no meaningful letter content.
- DRAFT means the letter contains non-whitespace text and may be edited.
- CONFIRMING means the user has requested burning and confirmation is pending.
- Canceling confirmation must preserve the letter.
- Confirming burning must atomically clear the original letter content and enter BURNING.
- BURNING and COMPLETION must contain no original letter text.
- Starting another letter returns to an empty editor.
- Concurrent burn operations must be prevented.

A separate DESTROYED letter-data state is not required.

### FR-10: Reduced-Motion and Animation-Failure Fallback — MUST

When the user enables reduced motion, the operating system requests reduced motion, or the burning animation cannot run:

1. Immediately clear the original letter content after confirmation.
2. Display a static illustration of ashes on the dark background.
3. Show the message "Your letter is gone."
4. Provide a visible "Continue" button.
5. Move to the completion screen when Continue is selected.

The fallback must:

- Avoid moving particles and flashing effects.
- Work with keyboard navigation.
- Be accessible to screen readers.
- Not reveal the original letter text.

## 2.5. Completion and Reflection

### FR-11: Completion Screen — MUST

The completion screen must display:

**Title:** It's gone.

**Supporting message:** You can leave this moment here.

Actions:

- "Write another letter".
- "Done for now".

"Write another letter" opens an empty editor.

"Done for now" returns to the welcome screen.

### FR-12: Emotional Check-in — SHOULD

The completion screen may display:

"How do you feel now?"

Available responses:

- Lighter.
- The same.
- Worse.

Requirements:

- Participation must be optional.
- No response may block completion.
- The app must not imply that feeling worse is a failure.
- Responses remain in application memory during the current session.
- Responses must not be uploaded or permanently stored.

## 2.6. Settings

### FR-13: Settings Screen — MUST

Settings must provide:

- Sound effects: On / Off.
- Reduced motion: On / Off.
- Privacy information.
- Application version.

Defaults:

- Sound: Off.
- Reduced motion: Follow the operating system preference until explicitly overridden.

Only non-sensitive settings may be stored in localStorage.

### FR-14: Privacy Information — MUST

The app must explain that:

- Letters are processed locally.
- Letter contents are not uploaded.
- Unfinished drafts are not automatically saved.
- Burning clears letter contents from application-controlled state.
- Browser or operating-system mechanisms may retain temporary information beyond the application's control.

The application must not promise guaranteed forensic deletion.

## 2.7. Offline Functionality

### FR-15: Offline Operation — MUST

After a successful initial load and asset caching:

- Writing must work offline.
- Burning must work offline.
- Completion and Settings must remain accessible.
- No backend API must be necessary.

The service worker must cache static application assets only.

## 2.8. Navigation and Draft Protection

### FR-16: Internal and Browser Navigation — MUST

The application must distinguish internal navigation from native browser navigation.

**Internal navigation:**

When a user attempts to leave the editor with a non-empty letter:

- Display a custom confirmation dialog.
- Explain that the unfinished letter will be lost.
- Provide "Keep writing" and "Discard letter".
- Canceling preserves the text.
- Confirming clears the text before navigating.

Opening Settings must preserve the current letter in memory and return the user to the editor afterward.

**Browser navigation:**

When reloading, closing the tab, or leaving the website:

- A `beforeunload` warning should be registered only while a non-empty letter exists.
- The application must remove the warning when no longer needed.
- The application must not assume that the browser will display the warning.
- The letter must not be persisted to support recovery.

Browser Back actions handled by the application's router must follow the internal navigation rules.

The application must remain correct if the browser terminates the page without displaying a warning.

---

# 3. Non-Functional Requirements

## 3.1. Performance

| ID | Requirement | Target |
|---|---|---|
| NFR-01 | Largest Contentful Paint | ≤ 2.5 seconds on representative mobile test conditions |
| NFR-02 | Interaction to Next Paint | ≤ 200 ms |
| NFR-03 | Animation frame rate | Target 60 FPS on capable devices |
| NFR-04 | Burning duration | 2–4 seconds |
| NFR-05 | Cumulative Layout Shift | ≤ 0.1 |
| NFR-06 | Initial JavaScript transfer size | Target ≤ 200 KB compressed |
| NFR-07 | Editor responsiveness | No noticeable input lag up to the 20,000-code-point limit |

These targets must be verified on representative devices.

Animation quality may adapt to device performance.

## 3.2. Accessibility

### NFR-08: WCAG Compliance — MUST

The application must target WCAG 2.2 Level AA.

Requirements:

- Keyboard-accessible controls.
- Visible focus indicators.
- Semantic HTML.
- Accessible confirmation dialogs.
- Screen-reader announcements for important state changes.
- Minimum text contrast of 4.5:1 for normal-sized text.
- Main interactive targets preferably 44 × 44 CSS pixels or larger.
- No interaction requiring gestures exclusively.
- Reduced-motion alternative.
- Sound-independent operation.
- Support for text scaling up to 200%.

## 3.3. Reliability

### NFR-09: State Consistency — MUST

- All state transitions must be valid.
- The application must prevent concurrent burning operations.
- Letter content must be cleared before displaying a burning or completion state.
- Returning from Settings must not accidentally destroy a draft.

### NFR-10: Error Recovery — MUST

- Animation failure must trigger the FR-10 fallback.
- Unsupported effects must not block completion.
- Exceptions must not expose sensitive text.
- The application must never restore a burned letter through its own state management.

### NFR-11: Offline Reliability — MUST

The application must work offline after required static resources have been cached.

### NFR-12: Browser Compatibility — MUST

The application must support recent stable releases of:

- Chrome.
- Safari, including iOS Safari.
- Firefox.
- Edge.

Core functionality must not depend on browser-specific animation APIs.

## 3.4. Security and Privacy

### NFR-13: Secure Transport — MUST

All application assets must be delivered through HTTPS.

### NFR-14: Data Minimization — MUST

No account or personally identifying information is required.

### NFR-15: No Letter Transmission — MUST

Letter contents must never be transmitted to:

- Application servers.
- Analytics services.
- Error-reporting services.
- External AI services.

### NFR-16: XSS Prevention — MUST

User text must be rendered as plain text using safe DOM APIs or React text rendering.

The application must not interpret letter content as HTML.

### NFR-17: Content Security Policy — MUST

The application must implement a restrictive Content Security Policy.

Requirements:

- Allow scripts only from approved sources.
- Avoid unsafe inline script execution.
- Restrict frames and unnecessary third-party resources.
- Prevent connections to unapproved destinations.

### NFR-18: Sensitive Data Handling — MUST

- Never log letter content.
- Never record keystrokes for analytics.
- Never use session replay.
- Clear original content after burn confirmation.
- Do not retain original text in animation objects or application-managed history.
- Do not promise forensic-level data erasure.

## 3.5. Maintainability

### NFR-19: Modular Architecture — MUST

Separate:

- UI components.
- Letter state management.
- Burning engine.
- Preferences.
- Offline functionality.

### NFR-20: Type Safety — MUST

Use TypeScript in strict mode.

### NFR-21: Automated Testing — MUST

Implement tests for:

- Letter validation.
- Character limits and Unicode handling.
- State transitions.
- Navigation warnings.
- Confirmation behavior.
- Privacy-sensitive state clearing.
- Animation fallback.
- Accessibility.
- Offline operation.

---

# 4. System Architecture

## 4.1. Architectural Approach

Burn It v1.1 must use a client-side PWA architecture.

No backend API or server-side database is required.

Primary components:

1. UI and navigation.
2. Letter editor.
3. Application state manager.
4. Burning engine.
5. Completion and reflection.
6. Preferences manager.
7. Service worker.

Static assets must be delivered through HTTPS and may be distributed using a CDN.

## 4.2. Technology Stack

| Layer | Technology | Purpose |
|---|---|---|
| Frontend | React | UI rendering |
| Language | TypeScript | Type safety |
| Build tool | Vite | Development and bundling |
| Styling | CSS Modules or CSS | Responsive appearance |
| Animation | Canvas 2D and CSS | Fire and paper effects |
| State management | React useReducer | Coordinated state transitions |
| Preferences | localStorage | Non-sensitive configuration |
| Offline caching | Workbox / Service Worker | Static asset caching |
| Unit testing | Vitest | Business logic testing |
| Component testing | React Testing Library | UI behavior |
| E2E testing | Playwright | Complete user scenarios |
| Hosting | Static HTTPS hosting, e.g. Cloudflare Pages | Deployment |

Avoid introducing unnecessary infrastructure such as Redux, PostgreSQL, Redis, or a custom REST API.

## 4.3. Suggested Project Structure

```text
src/
├── app/
│   ├── App.tsx
│   ├── appReducer.ts
│   ├── appTypes.ts
│   └── styles.css
│
├── components/
│   ├── Button/
│   ├── Modal/
│   ├── LetterPaper/
│   └── PageLayout/
│
├── features/
│   ├── letter/
│   │   ├── LetterEditor.tsx
│   │   └── letterValidation.ts
│   │
│   ├── burning/
│   │   ├── BurnScene.tsx
│   │   ├── BurnEngine.ts
│   │   └── particles.ts
│   │
│   ├── reflection/
│   │   └── EmotionalCheckIn.tsx
│   │
│   └── settings/
│       ├── SettingsScreen.tsx
│       └── preferences.ts
│
├── screens/
│   ├── WelcomeScreen.tsx
│   ├── EditorScreen.tsx
│   ├── BurnScreen.tsx
│   └── CompletionScreen.tsx
│
├── utils/
└── main.tsx
```

## 4.4. Data Model

### Letter State

```typescript
type LetterPhase =
  | "EMPTY"
  | "DRAFT"
  | "CONFIRMING";

interface LetterState {
  phase: LetterPhase;
  content: string;
}
```

### UI State

```typescript
type UIPhase =
  | "WELCOME"
  | "EDITOR"
  | "BURNING"
  | "COMPLETION"
  | "SETTINGS";
```

### Application State

```typescript
interface AppState {
  letter: LetterState;
  uiPhase: UIPhase;
  previousUIPhase?: UIPhase;
}
```

The implementation must enforce valid combinations.

For example:

- `uiPhase === "BURNING"` requires empty `letter.content`.
- `uiPhase === "COMPLETION"` requires empty `letter.content`.
- A cancellation from CONFIRMING preserves content.
- Settings preserves an unfinished letter when entered from the editor.

The confirmation dialog may be managed separately as an accessible modal, provided all letter-state invariants remain enforced.

### Preferences

```typescript
interface UserPreferences {
  soundEnabled: boolean;
  reducedMotion: boolean | null;
}
```

Here, `null` means the application follows the operating system's reduced-motion preference.

### Reflection

```typescript
type EmotionalResponse =
  | "lighter"
  | "same"
  | "worse"
  | null;
```

## 4.5. Data Flow

### Writing

User → Letter Editor → Application Reducer → In-memory letter content → UI.

### Burn Confirmation

User → Confirmation → Atomic state update → Clear content + enter BURNING → Sanitized visual animation → COMPLETION.

### Settings

User → Settings → Preferences Manager → localStorage.

### Offline Assets

Browser → Service Worker → Cached static assets → Application.

No letter data is passed to the service worker for caching.

## 4.6. Storage Policy

| Data | Storage | Retention |
|---|---|---|
| Letter content | In-memory state | Until burning or application state loss |
| Burning animation data | Temporary memory | Until animation ends |
| Sound preference | localStorage | Until cleared |
| Reduced-motion preference | localStorage | Until cleared |
| Reflection response | Session memory | Until session ends |
| Application assets | Service worker cache | Until cache update or removal |

No persistent letter archive is permitted.

---

# 5. UI/UX Design

## 5.1. Design Principles

The interface should be:

- Calm.
- Minimalist.
- Private.
- Emotionally neutral.
- Responsive.
- Accessible.

The experience should resemble a quiet, personal ritual rather than a gamified application.

## 5.2. Visual Style

| Element | Value |
|---|---|
| Background | `#16191D` |
| Surface | `#22262B` |
| Primary text | `#F0E4D5` |
| Secondary text | `#C4B7AB` |
| Ember accent | `#E8A46E` |
| Paper | `#EDE1CE` |
| Charred paper | `#46332B` |

Text and background combinations must be checked against accessibility contrast requirements.

Typography:

- Readable sans-serif for interface text.
- Optional decorative font for headings.
- At least 16px body text on mobile.
- Approximately 17–20px for letter writing.

Desktop content should be centered, with a maximum width of approximately 600px.

## 5.3. Screen 1: Welcome

Components:

- Burn It logo.
- Settings icon.
- Central flame illustration.
- Main message.
- Supporting description.
- "Write a letter" button.

Navigation:

- Write a letter → Editor.
- Settings → Settings.

Wireframe:

```text
┌────────────────────────────┐
│ BURN IT                 ⚙  │
│                            │
│                            │
│             🔥             │
│                            │
│   Some thoughts aren't     │
│       meant to stay.       │
│                            │
│  A private place for what  │
│    you need to let go.     │
│                            │
│  ┌──────────────────────┐  │
│  │    Write a letter    │  │
│  └──────────────────────┘  │
└────────────────────────────┘
```

## 5.4. Screen 2: Letter Editor

Components:

- Back button.
- Settings icon.
- Heading: "What's on your mind?"
- Privacy explanation.
- Paper-styled editor.
- Character counter.
- "Burn it" button.

The character counter must reflect the 20,000-code-point limit.

When the limit is exceeded, the editor must display an accessible warning.

Wireframe:

```text
┌────────────────────────────┐
│ ←                      ⚙   │
│                            │
│ What's on your mind?       │
│                            │
│ Your words aren't saved.   │
│                            │
│ ┌────────────────────────┐ │
│ │                        │ │
│ │ Write whatever you     │ │
│ │ need to let go...      │ │
│ │                        │ │
│ │                        │ │
│ └────────────────────────┘ │
│                            │
│  0 / 20,000 characters     │
│                            │
│  ┌──────────────────────┐  │
│  │       Burn it        │  │
│  └──────────────────────┘  │
└────────────────────────────┘
```

## 5.5. Screen 3: Confirmation Dialog

Components:

- Warning icon.
- "Ready to let it go?"
- Deletion explanation.
- "Light the match".
- "Keep writing".

The dialog must manage keyboard focus appropriately.

## 5.6. Screen 4: Burning

Components:

- Dark background.
- Virtual paper representation.
- Flames and embers.
- Fading ash effect.

Behavior:

- Original letter text has already been cleared.
- The visual representation must not contain the original text.
- Default animation duration: 2–4 seconds.
- Navigation controls should be minimized during the animation.

### Reduced-Motion Fallback

Instead of the animated scene, display:

```text
┌────────────────────────────┐
│                            │
│                            │
│            ✧               │
│                            │
│       [Ashes image]        │
│                            │
│    Your letter is gone.    │
│                            │
│                            │
│  ┌──────────────────────┐  │
│  │       Continue       │  │
│  └──────────────────────┘  │
│                            │
└────────────────────────────┘
```

The fallback must not use moving particles or flashing effects.

## 5.7. Screen 5: Completion

Components:

- Minimal decorative symbol.
- "It's gone."
- "You can leave this moment here."
- Optional emotional check-in.
- "Write another letter".
- "Done for now".

Wireframe:

```text
┌────────────────────────────┐
│                            │
│             ✧              │
│                            │
│         It's gone.         │
│                            │
│ You can leave this moment  │
│           here.            │
│                            │
│   How do you feel now?     │
│                            │
│ [Lighter] [Same] [Worse]   │
│                            │
│  ┌──────────────────────┐  │
│  │ Write another letter │  │
│  └──────────────────────┘  │
│                            │
│       Done for now         │
└────────────────────────────┘
```

## 5.8. Screen 6: Settings

Components:

- Sound toggle.
- Reduced-motion toggle.
- Privacy information.
- Application version.
- Back navigation.

Settings must preserve unfinished editor content while the user temporarily visits this screen.

## 5.9. Navigation Rules

Primary flow:

Welcome → Editor → Confirmation → Burning → Completion.

Additional transitions:

- Confirmation → Editor.
- Completion → Editor.
- Completion → Welcome.
- Welcome → Settings → Welcome.
- Editor → Settings → Editor.

Leaving an editor with unfinished content requires a discard confirmation for internal navigation.

During burning, the application must not permit returning to the previous letter.

---

# 6. Error Handling

| Scenario | Required behavior |
|---|---|
| Empty letter | Burn button disabled |
| Whitespace-only letter | Burn button disabled |
| Text exceeds 20,000 code points | Reject insertion and show warning |
| Large pasted text | Preserve existing content; do not silently truncate |
| Confirmation canceled | Preserve letter |
| Settings opened during editing | Preserve letter in memory |
| Internal navigation from editor | Ask before discarding |
| Browser navigation | Best-effort native warning |
| Page closes without warning | Draft may be lost |
| Animation unavailable | Show static ashes fallback |
| Burning interrupted | Never restore cleared content |
| Sound unavailable | Continue without sound |
| localStorage unavailable | Use default preferences |
| Offline | Continue using cached application resources |
| Check-in skipped | Allow completion without feedback |

---

# 7. Analytics and Product Validation

## 7.1. MVP Analytics Decision

Burn It v1.1 must not include production analytics infrastructure.

No tracking backend, event collection endpoint, or persistent user identifier is required.

Event names from earlier analysis remain conceptual and are not implementation requirements.

## 7.2. Validation Approach

The MVP must be evaluated through controlled usability testing and voluntary user feedback.

Recommended experiments:

1. First-time user journey completion.
2. Perceived usefulness after burning.
3. Interactive burning versus simple deletion.
4. Accessibility and comprehension testing.

The application must never collect the contents of participants' letters.

## 7.3. Suggested Evaluation Targets

| Metric | Initial hypothesis |
|---|---|
| Task completion without assistance | ≥ 85% |
| Burn completion rate in recruited tests | ≥ 70% |
| Positive emotional check-in among respondents | ≥ 60% |
| Check-in response rate | ≥ 50% |

These metrics must be calculated from controlled test observations or voluntarily supplied feedback, not undeclared production telemetry.

Seven-day retention is excluded from MVP measurement.

## 7.4. Future Analytics

If analytics are introduced later, a separate specification must define:

- Events and their schemas.
- Storage and processing.
- Privacy and consent requirements.
- Identifier strategy.
- Data retention.
- Opt-out behavior.
- Access controls.

Letter contents must remain excluded from analytics.

---

# 8. Testing and Quality Assurance

## 8.1. Unit Tests

Required:

- Letter validation.
- Unicode code-point counting.
- Maximum length enforcement.
- Whitespace-only handling.
- State transitions.
- Cancellation of burning.
- Atomic clearing on burn confirmation.
- Preferences fallback.
- Navigation rules.

## 8.2. Component Tests

Required:

- Welcome navigation.
- Editor functionality.
- Character-limit warnings.
- Confirmation modal.
- Settings navigation.
- Emotional check-in.
- Reduced-motion fallback.
- Keyboard accessibility.

## 8.3. End-to-End Tests

Main scenario:

1. Open Burn It.
2. Select Write a letter.
3. Write text.
4. Select Burn it.
5. Cancel.
6. Verify letter content remains.
7. Request burning again.
8. Confirm burning.
9. Verify original letter content is removed.
10. Complete burning.
11. Reach completion screen.
12. Start a new empty letter.

Additional scenarios:

- Paste more than 20,000 Unicode code points.
- Attempt internal navigation with a draft.
- Return from Settings without losing a draft.
- Refresh the browser.
- Disable motion.
- Simulate an animation failure.
- Test offline operation.
- Verify no letter transmission.
- Test screen-reader and keyboard behavior.

## 8.4. Release Criteria

The MVP can be released when:

- All MUST requirements are satisfied.
- The main user journey works on supported browsers.
- Letter contents are not deliberately persisted or transmitted.
- Character limits are enforced correctly.
- Burn confirmation is reliable.
- State transitions prevent restoring burned content.
- Reduced-motion fallback works.
- Navigation and draft-discard behavior are consistent.
- Core features work offline after caching.
- No critical security or accessibility issues remain.

---

# 9. Out of Scope

The following features are explicitly excluded from Burn It v1.1.

## 9.1. Accounts

- Registration.
- Login.
- User profiles.
- Password recovery.
- Social authentication.

## 9.2. Backend and Cloud Storage

- Custom backend API.
- Server-side database.
- Cloud letter storage.
- Cloud backup.
- Cross-device synchronization.
- Server-side processing of letters.

## 9.3. Artificial Intelligence

- AI therapist.
- Automatic psychological assessment.
- Sentiment analysis.
- LLM-generated responses.
- AI writing suggestions.

## 9.4. Social Functionality

- Public posts.
- Shared letters.
- Comments.
- Followers.
- Community feeds.

## 9.5. Gamification

- Streaks.
- Points.
- Levels.
- Badges.
- Leaderboards.
- Mandatory reminders.

## 9.6. Advanced Customization

- Theme marketplace.
- Complex 3D fire effects.
- Large collections of paper styles.
- Subscription tiers.
- Premium customization.

## 9.7. Persistent Journaling

- Letter archives.
- Saved drafts.
- Search history.
- Restoring burned letters.
- Automatic synchronization.

## 9.8. Analytics Infrastructure

- Production event logging.
- Cross-session user identifiers.
- Retention tracking.
- User behavior dashboards.
- Analytics APIs.

## 9.9. Device-Specific Enhancements

- Haptic feedback.
- Device vibration effects.
- Screen Wake Lock integration.
- Special screen-sleep prevention logic.

These are not required for MVP operation.

---

# 10. Implementation Plan

## Phase 1: Foundation

- Initialize React + TypeScript + Vite.
- Configure application architecture.
- Implement responsive base styling.
- Create Welcome and Settings screens.

## Phase 2: Letter Management

- Implement editor.
- Add 20,000-code-point validation.
- Implement application reducer.
- Add confirmation modal.
- Implement internal navigation warnings.
- Test state transitions and text clearing.

## Phase 3: Burning Engine

- Implement paper visualization.
- Create fire, charring, and ash effects.
- Ensure no original letter text enters the animation engine after confirmation.
- Implement reduced-motion fallback.
- Test failure recovery.

## Phase 4: Completion Experience

- Implement completion screen.
- Add optional emotional check-in.
- Integrate navigation.

## Phase 5: PWA, Privacy, and Security

- Configure manifest.
- Implement service worker and offline asset caching.
- Configure CSP.
- Audit dependencies.
- Verify no letter data transmission or persistent storage.

## Phase 6: Testing and Release

- Run unit, component, and E2E tests.
- Check mobile responsiveness.
- Verify keyboard and screen-reader accessibility.
- Test representative mobile devices.
- Conduct usability tests.
- Deploy over HTTPS.

---

# 11. Definition of Done

Burn It v1.1 is complete when a user can:

1. Open the app without an account.
2. Create and edit a private letter.
3. Write up to 20,000 Unicode code points.
4. Receive clear warnings about input limits and unsaved drafts.
5. Intentionally confirm burning.
6. Have the original letter content cleared immediately.
7. Experience either an accessible burning animation or static fallback.
8. Optionally reflect on their emotions.
9. Start another letter or leave.
10. Use the application offline after installation or initial successful caching.

The application must not require a backend, permanently store letters, or transmit private letter contents.

**Final principle:** Burn It must provide a simple, private, accessible way to express and symbolically release personal thoughts, without unnecessary infrastructure or features that distract from its purpose.