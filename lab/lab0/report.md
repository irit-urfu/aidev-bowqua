## Prompt

Create a polished one-page mini web application called **Burn It**.

The app must have only one simple scenario:

**The user opens the page → writes down a thought they want to let go of → presses "Burn It" → the text visually burns away and disappears → the user sees a short calming final message.**

The app should feel emotional, minimalistic, atmospheric, and memorable, while remaining technically simple.

### Core interaction

The page contains:

- A title: **BURN IT**
- A short subtitle: **Write it down. Watch it disappear.**
- One large textarea where the user can type a thought
- One primary button: **BURN IT**
- The button must remain disabled while the textarea is empty
- No navigation, no account, no settings, no extra pages, no unnecessary UI

When the user clicks **BURN IT**:

1. Disable the textarea and button
2. Make the text slightly shake or distort for a moment
3. Create a burning effect starting from the bottom or edges of the text
4. Use warm orange/red glow, fading, blur, or particles to imitate fire
5. Gradually destroy the text until it fully disappears
6. Fade out the textarea
7. Show the final message:

**Gone.**

**You don't have to carry every thought with you.**

After a few seconds, show a subtle secondary action:

**Burn another thought**

Clicking it should reset the page.

### Visual style

Use a dark, cinematic, minimalistic aesthetic.

- Background: near-black, deep charcoal, or very dark warm gray
- Main text: soft white, not pure white
- Accent colors: ember orange, muted red, warm amber
- Avoid bright gradients and overly colorful UI
- Use plenty of empty space
- The layout should feel calm and intentional
- Everything should fit comfortably on one screen on desktop
- The interface must also work well on mobile

The textarea should feel like the main object on the page.

Make it large, elegant, and clean.

Avoid obvious borders. Prefer subtle transparency, soft shadows, and a slight glow.

The **BURN IT** button should feel powerful but not aggressive.

Use uppercase lettering, slight letter spacing, and a warm glow on hover.

### Animation

The burning animation is the key part of the experience.

It should feel visually satisfying without being overly complex.

Prefer:

- flickering orange glow
- gradual opacity loss
- slight text distortion
- small ember-like particles
- soft blur
- subtle heat-wave feeling if possible

Do not use heavy libraries unless absolutely necessary.

CSS animations and lightweight JavaScript are preferred.

The animation should take roughly 1.5 to 3 seconds.

### UX details

- The user should immediately understand what to do
- Do not overload the interface with instructions
- Keep transitions smooth
- Do not use popups or alerts
- Do not store the user's text
- The text should exist only locally in the browser
- Do not send anything to a server
- Add proper hover and focus states
- Make the experience accessible and responsive

### Technical requirements

Build it using only:

- HTML
- CSS
- Vanilla JavaScript

Use three files:

- `index.html`
- `style.css`
- `script.js`

Do not use React, Vue, backend, database, authentication, or external frameworks.

Keep the code readable, simple, and well structured.

### Important design principle

This is not a productivity app and not a note-taking app.

The emotional action of letting go is the entire product.

Every visual and interaction should support this single moment:

**write → burn → release**

Do not add features that distract from this.

# Результаты:

Сайт, который был сделан Google 3.8 Flash (из ai-studio) и Vibecraft, визуально очень похожи, но если Google 3.8 Flash создал его за $39.8$ секунд, то Vibecraft - за $32$ минуты, что очень времязатратно, хотя сайт относительно идеи очень простой. Это как раз говорит о том, что для сложных проектов, возможно, Vibecraft нужен, так как там задействованы агенты, а для быстрых и простых решений пойдет и Flash. 