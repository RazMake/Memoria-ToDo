# Task list: how the Android app shows and finds tasks

Status: Decided

The Task list is the Android app's Task View screen: the open tasks grouped by their first tag, as on the desktop, each on its own card. A tap expands a task in place, a tap on a description's image opens it full screen, swipes resolve and delete, a long press selects text or shows a contact's card, and a floating button adds a task. Pulling the list down syncs at once.

[Delivery step 12](README.md#delivery-backlog) fixes four problems the user reported, in [the image viewer](#a-tap-on-a-descriptions-image-opens-it-full-screen-to-zoom), [mentions in a description](#a-long-press-on-a-mention-shows-the-contacts-card), [the description's height](#a-description-is-as-tall-as-its-content), and [returning from Edit](#task-view-shows-again-when-edit-closes).

## Behavior

### Open tasks show grouped by their first tag, with one task open at a time

A tap expands a task in place to show its rendered description, and expanding another collapses it. Titles show their inline Markdown as styled text, from [Rendering](../rendering.md#titles-and-the-editor-get-styled-spans-not-html), and links work as [Rendering](../rendering.md#only-web-links-open-in-the-browser) decides. A floating Add button opens Add from the [Task editor](task-editor.md#public-interface).

The user asked that Task View group its tasks as the [desktop's](../desktop/task-list.md#tasks-show-grouped-by-tag-beside-the-selected-tasks-description) does, in place of the row of tag chips that filtered the list, and that only a task's first tag counts. Proposed, each following the desktop's rules. Built in [step 10](README.md#delivery-backlog); its tests on an Android emulator haven't run yet:

- **A task shows in one group only: its [group tag's](../tasks.md#a-tasks-tags-are-an-ordered-list-and-the-first-one-groups-it)**, its first tag, or "No tag" when it has none. Its other tags place it nowhere else, but [search](#search-narrows-the-list) still finds it by any of them.
- **Groups come in the [tags' order](../tasks.md#each-tags-place-orders-both-apps-tag-groups), with "No tag" last**, the order the desktop shows. A group moved on the PC moves on the phone after the next sync, and a tag never moved shows first. Within a group, tasks keep their rank order. A group with no task to show is hidden.
- **Tasks sorts the open tasks into groups for both apps.** The desktop's Task list did it in its own copy; the phone is its second user, so the rule and the words "No tag" moved to [Tasks](../tasks.md#both-task-views-group-tasks-through-one-rule), with the desktop's behavior unchanged.
- **A group's heading shows its tag as one colored chip**, through the Task editor's [chip row](task-editor.md#public-interface), so a tag looks as it does in Add. "No tag" shows as plain text.
- **The phone doesn't move groups.** The order changes only by dragging groups on the desktop.
- **Resolved tasks stay one list below every group**, not grouped, as on the [desktop](../desktop/task-list.md#resolved-tasks-wait-behind-a-count-at-the-bottom).

### A tap on a group's heading collapses or expands it

Proposed, following the desktop's [collapsing groups](../desktop/task-list.md#a-click-on-a-groups-tag-collapses-or-expands-it). Built in [step 10](README.md#delivery-backlog); its tests on an Android emulator haven't run yet:

- **A tap anywhere on a heading collapses its group**, hiding its tasks, and another tap expands it. "No tag" works the same way.
- **A collapsed heading shows how many tasks it hides**, as the desktop's discreet "( 3 )" does, so a collapsed group isn't mistaken for an empty one. While a search runs, it counts the matching tasks it hides.
- **A link to a task, or the widget opening one, expands that task's group**, so its task shows.
- **Collapsing the group that holds the expanded task keeps that task expanded**, hidden with its group, as the desktop keeps the selection.

Decided by the session, a decision to confirm: **collapsed groups stay collapsed while the app runs, and nothing stores them.** The desktop forgets them when Task View closes, but the phone's Task View [closes](#swipes-resolve-and-delete-and-a-drag-moves-a-task) each time Edit, Add, or Configure opens, so every edit would expand them all again. So they stay collapsed across those screens and when Android recreates Task View, and every group starts expanded once Android ends the app. No file or other device changes.

### Each task sits on its own card

The user asked that each task stand apart, so it's clear where one ends. Decided by the session, a decision to confirm. Built in [step 10](README.md#delivery-backlog); its tests on an Android emulator haven't run yet:

- **Each task, open or resolved, shows on its own outlined card**, Material's [card](https://m3.material.io/components/cards/overview), with a small gap between cards. A wrapped title or an open description stays inside its card.
- **Group headings and "N resolved" aren't cards**, so they read as titles over the cards under them.
- Material is already a [dependency](README.md#the-app-runs-on-android-80-and-later-with-androidx-and-material), so cards add no package.

### Newly shown content scrolls into view

The user asked that what a tap shows come into view, so a tap never seems to do nothing. Proposed, each a decision to confirm. Built in [step 10](README.md#delivery-backlog); its tests on an Android emulator haven't run yet:

- **Expanding a task scrolls just enough to show the whole task**: its title, description, and Edit button. A task taller than the list puts its title at the list's top. A task already fully in view doesn't move.
- **The list checks again when the description's height arrives.** The web view knows its page's height only once the page has drawn, so the list scrolls again when the expanded task's height changes, unless the user has touched the list since the tap. So the list never fights the user's own scrolling.
- **Opening the resolved tasks scrolls to show them**: as many as fit under "N resolved", with "N resolved" at the list's top when they don't all fit. When the rows it shows aren't on screen yet, "N resolved" scrolls to the list's top, or as near as the list's end allows, since the list can't tell yet whether they fit. It's one smooth movement, never past the rows and back.
- **Expanding a group scrolls the same way**, to show its tasks. Collapsing scrolls nothing.
- **The list scrolls smoothly**, so the user sees where the new content came from. A [task link](#one-web-view-starts-the-first-time-a-task-expands) and the widget's `Show` keep scrolling to their task, by the same rule.

### A long press selects text to copy

The user asked to copy text from a task's title or description by a long press on a word. Proposed, each a decision to confirm. Built in [step 10](README.md#delivery-backlog); its tests on an Android emulator haven't run yet, nor the hand check of a long press in a description on a phone:

- **A long press on a word in a title or an open description selects that word**, with Android's selection handles and its menu, which offers Copy. The text can't be changed there; Edit changes it.
- **Selection copies what the reader sees**: a title's text without its Markdown characters, a mention's shown text, and the description's rendered text.
- **A tap still expands or collapses the task**, and a tap on a link still opens it, as before. A tap while text is selected only clears the selection.
- **The title's selection lives in the Task editor's [title helper](task-editor.md#public-interface)**, which already decides what a touch on a title does. The description's web view selects text by itself.
- **A long press no longer moves a task**, since it now selects text and shows [contact cards](#a-long-press-on-a-mention-shows-the-contacts-card). A drag starts as the [swipe section](#swipes-resolve-and-delete-and-a-drag-moves-a-task) says.

### A long press on a mention shows the contact's card

The user asked that a long press on a contact's name show the contact's card, as resting the pointer on a mention does on the [desktop](../desktop/task-list.md#resting-the-pointer-on-a-mention-shows-the-contacts-card). Proposed, each a decision to confirm. Built in [step 10](README.md#delivery-backlog); its tests on an Android emulator haven't run yet, nor the hand check of a long press in a description on a phone:

- **A long press on a mention, in a title or an open description, shows the card** instead of selecting text. In a title, it ends any existing text selection before showing the card. A tap on a mention still does nothing.
- **The card is for the contact the mention's address names**, as Contacts' [`ContactDetails.OfMention`](../contacts.md#both-apps-show-a-contacts-details-through-one-rule) finds it, through `ContactOf`. A mention whose contact isn't found shows no card, as on the desktop, and the long press does nothing.
- **It shows what the desktop's [card](../desktop/contact-list.md#a-contact-card-shows-a-mentioned-contacts-details) shows**: the full name as its heading, in Rendering's heading color, the group's heading under it, then the common fields, Alias, Title, Pronouns, Career path, and Reports to, each with its label and value as Contacts' `CardFields(false)` gives them. A field with no value doesn't show. You decided on November 30, 2026 that these rules live in [Contacts](../contacts.md#both-apps-show-a-contacts-details-through-one-rule), labels included, so both apps' cards say the same, and the desktop's Contact list uses them too.
- **The card shows only those common fields, at one level.** It has no button or other way to show every field, as you asked on December 1, 2026. Closing it, and Back, work as before. Both ways in, a long press on a mention in a title and in a description, open this same card.
- **The card reads the contact once, when it opens.** It doesn't change while it shows.
- **The description's web view reports a long press on a link**, through its [interface](#public-interface), and doesn't select the link's text. Task View shows the card for a mention, and does nothing for any other link.
- **Proposed for [step 12](README.md#delivery-backlog): in a description, a mention is a link on the phone**, so its long press reaches Task View like any link's. The user reported that a long press on a mention in a description shows no card. The cause: Rendering's page draws a mention as text with no link, as the [desktop needs](../rendering.md#a-mention-shows-on-a-colored-background), and Android's web view can report a long press only on a link or an image, so it selected text instead. So the phone shows Rendering's page with mention links, which look the same; the desktop's page keeps its plain mentions, as you chose on November 30, 2026. A tap on one still does nothing, since the browser check refuses a contact address. Decided by the session, a decision to confirm: the web view is still made with the app's context, not Task View's, and the hand check says whether text selection and its menu look right.
- **Proposed for [step 12](README.md#delivery-backlog): a title looks up the mention under the finger in its own list.** The user reported that on their phone, a long press on a mention in a title always selects the word and shows no card, while the emulator's test of it passes. The title asked Android for the mention object under the finger, then needed .NET to hand back that same object. The likeliest cause is that this hand-back fails in the released app, which is trimmed, unlike the emulator's Debug build; it can't be confirmed without the phone. Decided by the session, each a decision to confirm:
  - The [title helper](task-editor.md#public-interface) records where each mention and link sits in the shown text when it shows a title. It finds the one under the finger in that record, so it never asks Android for an object. A tap on a link works the same way.
  - Each title keeps one touch handler that a list refresh updates rather than replaces, so a refresh during a press doesn't lose where the press started.
  - A press counts as on a mention or a link only between where its text starts and ends on the pressed line, so a press anywhere on a mention's chip finds it, and a press on the plain text beside it doesn't. A link that wraps counts on each of its lines.
  - The emulator tests run a Debug build, so they may pass even before the fix; the hand check on the phone is what proves it.
- **The Task list makes the card**, since it's the phone's only screen that shows one. The Task list already uses Contacts and Rendering, so the [module map](../modules.md#module-map) doesn't change. If the Task editor's chips later show a card too, the card moves to the Task editor, which the Task list uses.

Decided by the session, each a decision to confirm:

- **The card is a Material bottom sheet**, sliding up from the screen's bottom, Android's usual way to show details on a phone ([bottom sheets](https://m3.material.io/components/bottom-sheets/overview)). Back, a tap outside it, or a swipe down closes it. A popup beside the mention, as on the desktop, would be cramped on a phone, and a mention near the screen's edge would leave it little room.
- **Task View logs each card it shows at Debug**, with the contact's alias, and a long-pressed mention whose contact isn't found. Showing a card changes nothing, so it writes no Information entry.

### One web view starts the first time a task expands

Proposed: one Android WebView shows every description, as [Rendering](../rendering.md#the-web-view-runs-no-scripts-and-loads-images-only-from-the-clones-address) allows. It's created the first time a task expands, not when Task View opens, so opening the app never waits for it. It's released when Task View closes. This is a decision to confirm.

Android screens get UX tests on an emulator, through the [DeviceRunners host](../technology-stack.md#devicerunners-runs-the-android-test-app), so the Task list gets its web view the way the desktop's [Formatted view](../desktop/formatted-view.md#the-app-supplies-the-web-view-and-the-browser) does: through an interface it publishes, which the composition root implements with Android's WebView and UX tests replace with a fake. Links open through a second interface for the browser, as on the desktop. Its view is an Android-only public part under the [platform's rule](platform.md#each-project-builds-for-the-pc-and-android-except-the-composition-root), chosen on November 28, 2026.

Decided by the session for [delivery step 4](README.md#delivery-backlog), each a decision to confirm:

- **The web view runs no scripts, opens no files itself, and loads images only from the clone's address**, as [Rendering](../rendering.md#the-web-view-runs-no-scripts-and-loads-images-only-from-the-clones-address) requires. It answers each request itself, through Android's [shouldInterceptRequest](https://developer.android.com/reference/android/webkit/WebViewClient#shouldInterceptRequest(android.webkit.WebView,%20android.webkit.WebResourceRequest)), by the [request rule](#one-rule-in-the-task-list-answers-the-web-views-requests) below, which asks [Tasks' page images](../tasks.md#both-apps-web-views-serve-images-through-one-rule) about the clone's address. The phone has no edit preview, so the composition root gives page images the clone's folder only. It needs no package beyond Android's own WebView.
- **The web view never navigates.** It reports each link the user taps, and the Task list applies Rendering's [browser check](../rendering.md#only-web-links-open-in-the-browser). A link in a title works the same way, and tapping it doesn't also expand the task.
- **A task link expands that task and scrolls to it.** When the task is resolved, "N resolved" opens first; when search hides it, the search clears, and when its group is collapsed, the group expands. The user decided that a link to a task awaiting deletion first uses that task's Undo, then opens it. When the task no longer exists, the list stays as it is and the message line says "This task no longer exists.", the desktop's words for a task deleted meanwhile.

### Teams links ask which app opens them

The user chose Android's app picker for Teams links instead of the default browser, so a personal browser doesn't take the link before the user can choose work-profile Teams. The Task list asks the browser interface to show the picker, passing the full address unchanged. Other web links keep opening as before.

Decided by the session, a decision to confirm: a Teams link uses HTTPS on the default port and has the host `teams.microsoft.com`, matched without regard to case. Any path on that host qualifies; other hosts, including subdomains and other Teams domains, do not.

The composition root implements the picker with Android's [createChooser](https://developer.android.com/reference/android/content/Intent#createChooser(android.content.Intent,%20java.lang.CharSequence)), with Android's own title and the new-task flag on the outer intent. Android offers work-profile apps only when the organization's [cross-profile policy](https://developer.android.com/work/managed-profiles#prevent_failed_intents) permits it. The app cannot force a work-profile target or override that policy, and requests no cross-profile permission.

The Task list logs the choice at Debug and the handoff at Information, as for other web links. A successful handoff means Android accepted the request, not that the user chose an app or that Teams opened the conversation. The phone check must confirm the picker appears and, where policy allows, offers work-profile Teams; unit tests prove the routing and address preservation, not the phone's policy or installed handlers.

### One rule in the Task list answers the web view's requests

Android's WebView sends every load through shouldInterceptRequest, the page itself included, from a thread other than the UI thread, as its [documentation](https://developer.android.com/reference/android/webkit/WebViewClient#shouldInterceptRequest(android.webkit.WebView,%20android.webkit.WebResourceRequest)) says. So one rule decides each answer, and the web view only passes the request in and the answer back:

| Request | Answer |
| --- | --- |
| The page itself, Android's main-frame load | Left to Android, which loads the page Show gave it |
| Any other request that begins with the clone's address exactly as the web view writes it, with no query or fragment | What [page images](../tasks.md#both-apps-web-views-serve-images-through-one-rule) find for its path, as the address spells it, undecoded |
| Anything else, such as another host or a `data:` address | "404 Not Found", so nothing else loads |

- **The page is the only main-frame load.** The web view never navigates: it reports each tapped link and cancels it, as [above](#one-web-view-starts-the-first-time-a-task-expands). So leaving every main-frame load to Android lets in only the page. Answering the page itself would replace every description with Android's "Webpage not available" error page.
- **The clone's address must match exactly as the web view writes it.** Chromium writes every request address in canonical form, with the host lowercased and the default port dropped, so an address spelled another way doesn't occur, and gets 404 if it does. You chose this on November 30, 2026.
- **The rule is a small public type of the Task list, `DescriptionRequests`, checked by PC unit tests.** The composition root's [web view](../../../src/Android/App/DescriptionWebView.cs) keeps everything that needs Android: it gives each request's method, address, and whether it's the main frame to the rule, and turns the answer into Android's response, or into none for the page. You chose this on November 30, 2026.
- **A page that fails to load makes the web view fail.** A network error or an HTTP error status for the page raises the web view's `Failed`, as the [failure modes](#failure-modes) say, so the description shows as plain Markdown, never as Android's error page.
- **The desktop doesn't use it.** Its [WebView2](../../../src/Desktop/App/WpfDescriptionWebView.cs) asks only about requests to the clone's address, through a request filter, and never sends the page itself.

Decided by the session, each a decision to confirm:

- **The rule logs nothing.** Its choice is made per request, which [Logging](../logging.md#every-operation-failure-and-decision-is-logged-where-it-happens) keeps out of the log. Page images log each failed read at Warning, and Task View logs a failed page at Error, with the reason that names the HTTP status.
- **An address with a query is refused**, as the phone's web view refused it before. You chose on November 30, 2026 to refuse one with a fragment too. The desktop's web view drops both and serves the path; the image links the apps make never have either.

### A tap on a description's image opens it full screen, to zoom

The user asked that a tap on an image in a description open it large, with zooming in and out, since an image can be too small to see in the description. Proposed for [step 12](README.md#delivery-backlog):

- **A tap on an image in an open description opens it full screen**, over Task View, fitted to the screen on a black background. Pinching zooms in and out, from fitted up to five times that size, and a drag moves around a zoomed image. Back closes it, and Task View shows as it was.
- **An image inside a link stays a link**: a tap opens the link, as [above](#one-web-view-starts-the-first-time-a-task-expands). An image from outside the clone already shows as a link, as [Rendering](../rendering.md#the-web-view-runs-no-scripts-and-loads-images-only-from-the-clones-address) says, so only the clone's images open.
- **The viewer shows only what the description showed**: it loads the image from the clone's address, through the same [request rule](#one-rule-in-the-task-list-answers-the-web-views-requests), and runs no script.

The viewer is a second web view, with Android's own pinch zoom turned on and its zoom buttons hidden, showing a one-image page that [Rendering](../rendering.md#one-image-shows-on-a-page-of-its-own-to-zoom) makes; you chose it on November 30, 2026. It reuses what's built and checked: the composition root makes it, as it makes the description's, and its image loads through the same request rule, so the phone keeps one way to load images and needs no new dependency.

Decided by the session, each a decision to confirm:

- **The web view reports a tap on an image itself.** Android's web view reports taps only on links, so the composition root's web view asks Android's [hit test](https://developer.android.com/reference/android/webkit/WebView#getHitTestResult()) what lies under a confirmed single tap, so a double tap or a long press doesn't count. For an image that isn't inside a link, it raises `ImageTapped` with the image's address. Task View opens the viewer only when the address begins with the web view's `CloneAddress`, and ignores any other, logging it at Debug, so that check runs in PC unit tests. A tap that only clears a text selection may also open the viewer; the hand check says whether it does.
- **The viewer stays open when Android recreates Task View**, such as on rotation, so turning the phone to see a wide image works. Its zoom starts again fitted. Like the description's, its web view is released when Task View stops and made again when it starts.
- **Task View logs each image it opens at Debug**, with its address. Opening one changes nothing, so it writes no Information entry.
- **The viewer is a full-screen dialog over Task View**, holding the viewer's web view. Back cancels the dialog, which closes the viewer, so Task View needs no Back handling of its own. When Task View stops, the dialog closes with it, and it opens again when Task View starts.
- **A tap on another image while a viewer is open replaces it**: Task View releases the open viewer's web view first. Back from the new one returns to Task View, not to the first image.

### A description is as tall as its content

The user reported that descriptions show much taller than their content. The cause: the web view sets its own height in pixels from the page's height, and Android's web view counts a page as at least as tall as the view showing it. So the one web view, which every expanded task reuses, can grow but never shrink. Proposed for [step 12](README.md#delivery-backlog):

- **An open description is as tall as its content**, with no empty space under its last line, and shrinks when a shorter description shows in its place.
- **Selecting text, or a long press on a mention, doesn't change its height.** The user reported a description that stayed tall after a long press until the app restarted.
- **The list still [scrolls again](#newly-shown-content-scrolls-into-view) when the description's height arrives.**

Decided by the session, a decision to confirm: **the web view's height is Android's `WRAP_CONTENT`**, set once where the composition root makes it, and the web view no longer sets a height of its own. With it, Android's web view lays the page out as if the view had no height, so the page is as tall as its content, and the view asks for a new layout whenever that height changes, as Chromium's [layout sizer](https://chromium.googlesource.com/chromium/src/+/main/android_webview/java/src/org/chromium/android_webview/AwLayoutSizer.java) does. UX tests' fake web view is a text view of fixed height, so only a hand check on a phone proves it: a long description, then a short one, then a long press in it.

### Task View shows again when Edit closes

The user reported that saving an edit closes the app, and that Back in Edit leaves the app instead of returning to Task View. Both are most likely one crash. Task View stops when Edit opens, and releases its web view. But its list kept watching the released view's height, and when Edit closes and Task View starts again with a new web view, the list stops watching the old one. That call fails, since the view is gone, and Android ends the app. Proposed for [step 12](README.md#delivery-backlog):

- **Closing Edit, by Save or by Back, shows Task View again**, with the edited task still expanded, its description in a new web view, and the app running. Back with changes shows the Undo bar, as [Edit](task-editor.md#edit-opens-the-same-screen-for-a-task-in-task-view) says. Back in Task View then leaves the app, as Back does on an app's first screen.
- **Nothing in Task View uses a web view after releasing it.** So Task View also keeps running after a web view fails, and when it shows again after Add, Configure, Home, or a rotation, with a task expanded. The list doesn't stop watching a released view's height; it only forgets that view and ignores any height change that isn't from the view it watches. Decided by the session, a decision to confirm.

No crash log exists, since this PC has no Android device or emulator. So the UX test that follows this path on an emulator, below, must fail before the fix. If it doesn't, the cause is elsewhere, and the coder looks again before changing anything.

### Swipes resolve and delete, and a drag moves a task

- **Swipe right resolves a task.** Swipe left deletes it, and an Undo bar shows. A setting in [Configure](configure.md#each-setting-has-one-owner) swaps the two directions.
- **A drag moves a task.** The moved task gets its new rank from [Tasks](../tasks.md#rank-is-a-text-key-that-sorts-between-its-neighbors).
- **Edit opens the full-screen editor.** An expanded task has an Edit button, which opens it in the [Task editor](task-editor.md#edit-opens-the-same-screen-for-a-task-in-task-view).

RecyclerView's [ItemTouchHelper](https://developer.android.com/reference/androidx/recyclerview/widget/ItemTouchHelper) handles both swipes and the drag.

The user asked that a swipe show what it will do before it acts, that it take a deliberate move, and that a delete be undoable; the Undo bar sits under the floating Add button today, which hides its Undo. The user asked for red for delete and blue for resolve. Proposed, each a decision to confirm. Built in [step 10](README.md#delivery-backlog); its tests on an Android emulator haven't run yet, nor the hand check of how swipes look and how far they go on a phone:

- **A sliding card uncovers its action's color and icon**: red with a trash can for delete, and blue with a check mark for resolve. On a resolved task, the resolve swipe reopens it, in blue with a reopen arrow. The icon sits near the side the card uncovers.
- **The swap setting moves the color and icon with the action**, so blue always means resolve, whichever side it's on.
- **The colors are Rendering's [palette](../rendering.md#six-colors-read-well-in-light-and-dark-themes) red and blue, in their light-theme values in both themes**, so a white icon on them stays readable in the dark theme too, where the palette's lighter values would wash it out.
- **The color stays faded until letting go would act, then turns full**, so the user sees when a release will resolve or delete.
- **A swipe acts only when it's deliberate.** The card must slide clearly further than half its width, Android's default, before letting go acts, and a quick flick no longer acts on its speed alone. A shorter slide springs back and does nothing, so a scroll that drifts sideways never resolves or deletes. The exact distance and speed live in code.
- **The Undo bar shows above the floating Add button**, as Material's [Snackbar](https://m3.material.io/components/snackbar/overview) placed over the button, on the Snackbar's contrasting background, so nothing covers Undo and the bar stands out from the list. It keeps the platform's [Undo timing](../modules.md#one-pending-undo-waits-10-seconds-at-a-time), so the Snackbar stays until Task View hides it.
- **Undo shows the task again in its place, fully in view**, with no part of its card still slid aside. Like a [task link](#one-web-view-starts-the-first-time-a-task-expands), it clears a search that hides the task, expands its collapsed group, and opens "N resolved" for a resolved task, then scrolls to it, but it leaves the task collapsed.
- **A drag moves a task only within its group**, as on the [desktop](../desktop/task-list.md#tasks-show-grouped-by-tag-beside-the-selected-tasks-description). A dragged task can't leave its group, and can't cross between the open and resolved tasks.
- **A drag starts from a handle at each card's end**: a press and move on it moves the task at once, with no long press, since a long press now [selects text](#a-long-press-selects-text-to-copy). You chose this on November 30, 2026: it's the one start a user can see, and every long press means "select or show a card".

Proposed: the task's file is deleted when the Undo bar goes away or Task View closes, as on the [desktop](../desktop/task-list.md#keys-and-the-mouse-reorder-resolve-and-delete). This is a decision to confirm.

Decided by the session for [delivery step 4](README.md#delivery-backlog), each a decision to confirm:

- **The Undo bar works as the desktop's**: it shows for about 10 seconds, one bar at a time, and a new delete or discarded edit finishes the earlier one at once. Resolve has no Undo bar, as on the [desktop](../desktop/task-list.md#resolved-tasks-wait-behind-a-count-at-the-bottom).
- **Task View closes when its screen stops**, Android's [onStop](https://developer.android.com/guide/components/activities/activity-lifecycle#onstop), which runs on Back, on Home, and when another app or screen comes in front. So a pending delete happens then, as Add keeps its draft then, since Android may end a stopped app without warning. A delete that fails then shows its message the next time Task View shows, as on the desktop.
- **A drag moves a task between the neighbors it's dropped between**, among its group's shown tasks, through Tasks' [move](../tasks.md#rank-is-a-text-key-that-sorts-between-its-neighbors), also while search narrows the list, as on the desktop.
- **Edit and its Undo follow the desktop's [discarded edit](../desktop/task-list.md#edit-description-turns-the-right-side-into-the-editor)**: Back from an Edit with changes shows the same Undo bar, labeled "Edit discarded", and the edit's waiting images are deleted when the bar goes away or Task View closes. Starting an Edit first finishes that task's pending Undo bar, then deletes any images an earlier edit of it left. You chose the Task editor's [discarded-edit event](task-editor.md#public-interface) on November 28, 2026: it gives the task as the edit started and the edited draft, and Undo reopens Edit with both, so a later Save still checks the task against where the edit started.
- **Opening Edit, Add, or Configure finishes every pending Undo bar**, not only the edited task's, because each screen comes in front and stops Task View, as the bullet above says. The desktop keeps other tasks' bars when an edit starts, since its editor opens beside the list.

### Search narrows the list

Search works as on the [desktop](../desktop/task-list.md#search-narrows-the-list), and opens from a button in the top app bar. Decided by the session, each a decision to confirm: search matches as [Tasks' search](../tasks.md#tags-are-lowercase-with-hyphens-and-search-ignores-case) decides, and closing the search box with its button clears the search. An active search stays visible when Android recreates the screen.

The user reported on December 1, 2026 that Back with the search box open leaves the app, and asked that it close the search instead:

- **Back closes an open search box**, empty or not, as its button does: the box hides, the search clears, and the list shows every task again, with each group collapsed or expanded as the user left it. Only Back with the box closed leaves the app, so the next Back does.
- **Whatever shows over the box takes Back first, as now**: Android's keyboard, the box's ["@" list](task-editor.md#a-plain-text-field-can-offer-contacts-by-alias), a contact's [card](#a-long-press-on-a-mention-shows-the-contacts-card), and the [image viewer](#a-tap-on-a-descriptions-image-opens-it-full-screen-to-zoom) each close on their own Back, and the search stays as it was.

Decided by the session, each a decision to confirm: whether the box is open lives in Task View's model beside the search text, so PC unit tests cover these rules, and an empty open box now also stays open when Android recreates the screen. No UX test is added: the path that recreates Task View with a search goes on to press Back, so the count stays at [ten](#ux-tests-follow-task-views-common-paths).

Proposed, with the [tag groups](#open-tasks-show-grouped-by-their-first-tag-with-one-task-open-at-a-time), each a decision to confirm. Built in [step 10](README.md#delivery-backlog); its tests on an Android emulator haven't run yet:

- **The row of tag chips and its filter go away.** Groups take their place, as on the desktop, which dropped its tag filter since its groups collapse. Search still matches every tag a task has, first or not, so a task can still be found by any of its tags.
- **Search keeps the groups**: each group shows only its matching tasks, a group with none hides, and each collapsed group stays as the user left it. "N resolved" counts the matching resolved tasks.
- **A tag changes only through Edit**, as before.

**Decided by the user for [delivery step 8](README.md#delivery-backlog): typing "@" in the search box offers contacts by alias**, as the [desktop's search box](../desktop/task-editor.md#a-plain-text-box-can-offer-contacts-by-alias) does, with the editor's "@" list without its template button, inserting `@` and the alias.

Decided by the session for step 8, each a decision to confirm:

- **The search box attaches the Task editor's [`ContactAliasList`](task-editor.md#a-plain-text-field-can-offer-contacts-by-alias)**, so the list, its rows, and its rules have one home on the phone.
- **A word such as `@anap` finds every task that mentions that contact**, by the [desktop's rules](../desktop/task-list.md#search-narrows-the-list), whether it was chosen from the list or typed: Contacts' [`ContactSearch`](../contacts.md#both-apps-share-their-mention-rules-through-contacts) splits off the words that name a contact, Tasks' search matches the other words, and only the tasks that mention every named contact stay. A word whose rest finds no contact matches as a plain word. A pick changes the box's text, so the list narrows at once, as typing does.
- **The search follows contact changes**: when Contacts changes, Task View matches the box's text again, as it shows mentions again.
- **Task View logs at Debug how many contacts a changed search names**, beside the search it already logs, so a search that finds less than expected can be traced to a word that named a contact. A search reads only loaded tasks and contacts, so nothing in it can fail.
- **The splitting and the matching are checked by Contacts' PC tests**, and Task View's use of them by its own PC tests on the screen's plain class. One UX test on a device follows the common path: typing "@" and part of a name in the search box, tapping the contact, and seeing the box hold `@` and the alias and the list keep only the tasks that mention that contact. Task View's [UX tests](#ux-tests-follow-task-views-common-paths) list it with the others.

### Resolved tasks wait behind a count at the bottom

Resolved tasks are hidden, as [purpose and scope](../purpose.md#resolved-tasks-stay-for-a-week-then-are-deleted) decides. Proposed: "N resolved" at the bottom of the list shows them, as on the [desktop](../desktop/task-list.md#resolved-tasks-wait-behind-a-count-at-the-bottom), and the resolve swipe reopens a resolved task. This is a decision to confirm.

### Mentions show each contact's current details

The user decided that the phone shows mentions as the desktop does, so a mention in a title or a description shows the contact's current details, as the [desktop's Task list](../desktop/task-list.md#mentions-show-each-contacts-current-details) says, on Rendering's mention background, and a tap on it does nothing. A long press on it shows the contact's [card](#a-long-press-on-a-mention-shows-the-contacts-card). The composition root gives the Task list [Contacts](../contacts.md#public-interface) for it.

### Pulling the list down starts a sync

Opening the app starts a sync, as [Shell](shell.md#sync-runs-while-the-app-is-open-and-every-few-hours-in-the-background) decides, and pulling the list down starts one at once, like the [desktop's Sync button](../desktop/task-list.md#task-view-syncs-when-it-opens-and-on-its-sync-button). Android's standard control for this gesture, [SwipeRefreshLayout](https://developer.android.com/develop/ui/views/touch-and-input/swipe/add-swipe-interface), handles it. Its package, [Xamarin.AndroidX.SwipeRefreshLayout](https://www.nuget.org/packages/Xamarin.AndroidX.SwipeRefreshLayout/1.2.0.3) 1.2.0.3, is a new dependency, listed with the [other libraries](README.md#the-app-runs-on-android-80-and-later-with-androidx-and-material).

### Task View shows sync status and banners

Proposed, each a decision to confirm:

- When the phone is offline or sync fails, a line under the top app bar says so, with the last successful sync time. [Configure](configure.md#configure-shows-how-sync-is-doing) shows the details.
- A banner at the top shows a message with an action, such as a newer version to install. Shell uses it for [updates](shell.md#updates-come-from-this-repositorys-github-releases).

**Decided by the user for [delivery step 7](README.md#delivery-backlog): a banner has a message and at most one action, and no close button.** An update stays in view until it's installed; a user who doesn't want it sees it each time Task View opens, until the next version.

Decided by the session for [delivery step 5](README.md#delivery-backlog), each a decision to confirm. Banners wait for [step 7](README.md#delivery-backlog):

- **The status line uses the desktop's words**, from [Sync's shared status words](../sync.md#both-apps-use-four-helpers-sync-publishes): why sync fails or can't reach the host, then the last successful sync. It shows only once the phone is configured, as you chose on November 28, 2026 with Shell's [rule for passes before setup](shell.md#nothing-shows-the-passes-that-run-before-the-phone-is-configured), and hides when a sync succeeds. Tapping it opens Configure through the same action as the Settings item.
- **Pulling down while a sync runs waits for that sync**, with the spinner showing, and starts no second one. The spinner shows while the sync this pull asked for runs, then hides.
- **A pull that fails shows why in the status line**, worded as the desktop's Sync button words it. A phone that isn't ready to sync, such as one with no key, shows Sync's reason. Decided by the session, a decision to confirm: a pull's own failure shows even before the phone is configured, since the user asked for that sync; only the sync status waits for setup.
- **The spinner mirrors whether a pass runs, and a pull's failure line drops when Sync publishes a new status.** So the spinner also shows for a pass started elsewhere, as on the desktop. Decided by the session, a decision to confirm.
- **Task View logs each pull at Information.** A failed pass is logged at Error where it ends, in the shared requests, as on the desktop.

### A Settings item opens Configure

The menu of Task View's top app bar has a Settings item, where Android apps usually put settings. It's how a configured phone reaches [Configure](configure.md), since [Shell](shell.md#four-ways-lead-into-the-app) opens Configure only until the phone is configured. The Task list can't use Configure, as the [module map](../modules.md#module-map) says, so the item calls an action the composition root passes to Task View's create method. You chose this on November 26, 2026.

### UX tests follow Task View's common paths

Task View may have at most [ten UX tests](../test-selection.md#each-screen-has-at-most-10-ux-tests). It has ten, in [tests/Android/Tests/TaskList/TaskView](../../../tests/Android/Tests/TaskList/TaskView): five for its content, including the search box's "@" list and the banner, one for pulling down, one for its buttons, and three that [step 10](README.md#delivery-backlog) added. Proposed, each a decision to confirm: the three new UX tests follow the paths below, and unit tests on the screen's plain classes cover every other rule on this page, with its edge cases and errors. These tests are written, and the unit tests pass; the UX tests haven't run yet, since they need an Android emulator. The table lists each new path and what its test checks on the way:

| Path | What the test checks on the way |
| --- | --- |
| Swiping a task to delete it, then undoing | A short slide uncovers the red delete color and springs back with nothing deleted; a full slide deletes; Undo shows above the floating Add button, not under it; Undo shows the task again in its place, fully in view |
| Collapsing a group and opening tasks | Headings come in the tags' order with "No tag" last; a tap collapses a group and shows its count; expanding a task near the list's bottom brings its description into view; opening the resolved tasks brings them into view |
| Long-pressing a title | A long press on a word selects it and moves no task; a long press on a mention shows the contact's card with its heading and common fields, and no way to show more |

UX tests use a fake web view, so a long press in Android's real web view, and how a swipe looks on a phone, are checked by hand, as [step 10](README.md#delivery-backlog) says. Existing UX tests that find a task in the list keep working under its group heading, so the count stays at ten. The widget's top open tasks stay in rank order, ungrouped, so nothing about them changes.

Proposed for [step 12](README.md#delivery-backlog), a decision to confirm: it adds no UX test, so the count stays at ten. Two existing paths go further, and PC unit tests cover every other rule of step 12, with its edge cases and errors:

| Existing path | What it also checks |
| --- | --- |
| Expanding a saved task and opening it in Edit | When Edit closes, Task View starts again with the task still expanded, in a new web view, and keeps running |
| Long-pressing a title | A long press on a mention in a collapsed task's title shows its card, after .NET and Java have both collected unused memory, as a while of use would; a tap on a description's image opens the viewer full screen, and Back closes it with the task still expanded |

For the first path to fail as the real crash does, the fake web view releases its Android view when it's disposed, as the real one does, and the test host stops and starts the same Task View, as Edit opening in front does; recreating Task View makes a new list, which hides the crash. Only a real web view shows the description's height, a tap on a real image, a long press on a mention in a description, and pinch zoom, so those are checked by hand on a phone, along with a long press on a title's mention in the released app.

## Public interface

Shell uses these parts:

- **Show Task View**: opens the screen, with one task expanded if Shell names it.
- **The swipe direction**: which way resolves. Shell sets it from Configure's setting, so the Task list doesn't use Configure.
- **Show a banner**: a message and its action, at the top of the list.
- **The top open tasks**: the first open tasks in rank order, with a notice when they change. Shell's widget shows them.

[Delivery step 4](README.md#delivery-backlog) gives Task View what it shows and changes, and its swipe direction. Banners and the top open tasks wait for later steps:

```csharp
namespace Memoria.ToDo.Android.TaskList;

public interface ITaskViewScreen
{
    /// Opens Task View in front of the app's other screens.
    void Show();

    /// Whether swiping left resolves a task and swiping right deletes it. False, so swipe right resolves,
    /// until Shell sets it. A change applies from the next swipe.
    bool ResolveSwipesLeft { get; set; }
}

/// Opens web links through the system's default handler or app picker.
public interface IDefaultBrowser
{
    /// Opens the address. Task View passes only addresses that pass Rendering's browser check.
    /// Throws InvalidOperationException when no app can open it.
    void Open(string address);

    /// Shows Android's app picker for the address, subject to the device's cross-profile policy.
    /// Task View passes only addresses that pass Rendering's browser check.
    /// Throws InvalidOperationException when the picker can't open.
    void OpenWithChooser(string address);
}

public static class TaskViewScreen
{
    /// Prepares Task View. Its Show asks screens to open Task View's activity, which shows, moves, resolves,
    /// reopens, deletes, and searches tasks through tasks, orders the tag groups by tagOrder and colors their
    /// headings' chips from tagColors, creates one web view from webViews the first time a task expands, opens web links
    /// through browser, opens add from its floating button and edit from Edit, and times its Undo bar with time.
    /// Throws ArgumentNullException when an argument is null.
    public static ITaskViewScreen Create(
        Memoria.ToDo.Shared.Tasks.ITasks tasks,
        Memoria.ToDo.Shared.Tasks.ITagOrder tagOrder,
        Memoria.ToDo.Shared.Tasks.ITagColors tagColors,
        System.Func<IDescriptionWebView> webViews,
        IDefaultBrowser browser,
        Memoria.ToDo.Android.TaskEditor.IAddScreen add,
        Memoria.ToDo.Android.TaskEditor.IEditScreen edit,
        System.Action openSettings,
        System.TimeProvider time,
        Memoria.ToDo.Android.Platform.IScreenOpener screens,
        Serilog.ILogger logger);
}
```

Proposed for [delivery step 5](README.md#delivery-backlog), a decision to confirm: `Create` also takes Sync, for the pull-down and the status line. This declaration replaces step 4's, with its callers adapted, and the Task list's project gains a reference to Sync's, which the [module map](../modules.md#module-map) proposes:

```csharp
public static class TaskViewScreen
{
    /// As step 4's Create, and also runs a sync through sync when the list is pulled down, and shows sync's
    /// status under the top app bar. Throws ArgumentNullException when an argument is null.
    public static ITaskViewScreen Create(
        Memoria.ToDo.Shared.Tasks.ITasks tasks,
        Memoria.ToDo.Shared.Tasks.ITagOrder tagOrder,
        Memoria.ToDo.Shared.Tasks.ITagColors tagColors,
        System.Func<IDescriptionWebView> webViews,
        IDefaultBrowser browser,
        Memoria.ToDo.Android.TaskEditor.IAddScreen add,
        Memoria.ToDo.Android.TaskEditor.IEditScreen edit,
        Memoria.ToDo.Shared.Sync.ISyncService sync,
        System.Action openSettings,
        System.TimeProvider time,
        Memoria.ToDo.Android.Platform.IScreenOpener screens,
        Serilog.ILogger logger);
}
```

The web view's common interface follows the desktop's [port](../desktop/formatted-view.md#the-app-supplies-the-web-view-and-the-browser), without the image resize the phone doesn't have. PC unit tests replace these members:

```csharp
namespace Memoria.ToDo.Android.TaskList;

/// The web view an expanded task's description shows in. Its members are used, and its events raised,
/// on the UI thread. Task View releases it when it closes.
public partial interface IDescriptionWebView : System.IDisposable
{
    /// The address the clone's images load from: absolute, http or https, and ending in "/".
    System.Uri CloneAddress { get; }

    /// Shows the page in place of the one shown, with scripts off.
    void Show(string page);

    /// Raised with the address of a link the user tapped. The web view opens nothing itself.
    event System.EventHandler<string>? LinkClicked;

    /// Raised once, with the reason, when the web view can't show pages any more, such as when Android
    /// ends its renderer, or the page itself fails to load.
    event System.EventHandler<string>? Failed;
}
```

Its Android-only partial declaration, in `IDescriptionWebView.Android.cs`, adds the native view. Its public API lines live in the module's `AndroidAPI` folder, as the [platform's rule](platform.md#each-project-builds-for-the-pc-and-android-except-the-composition-root) says:

```csharp
using Android.Views;

namespace Memoria.ToDo.Android.TaskList;

public partial interface IDescriptionWebView
{
    /// The view that shows the page, as tall as the shown page at the view's width.
    View View { get; }
}
```

The web view's [request rule](#one-rule-in-the-task-list-answers-the-web-views-requests) is common to both builds, so PC unit tests check it. Only the composition root's web view uses it. You chose it on November 30, 2026; its shape was decided by the session, a decision to confirm:

```csharp
namespace Memoria.ToDo.Android.TaskList;

/// What the description web view answers to each request: the page itself is Android's to load, the clone's
/// address serves what page images find, and nothing else loads. Safe to call from any thread at once.
public sealed class DescriptionRequests
{
    /// Answers requests to addresses that begin with cloneAddress as written, from images.
    /// Throws ArgumentNullException for a null argument, and ArgumentException when cloneAddress isn't absolute.
    public DescriptionRequests(Memoria.ToDo.Shared.Tasks.PageImages images, System.Uri cloneAddress);

    /// The answer to a request with this method for address, the full address as the web view gives it.
    /// Null when forMainFrame, so the web view loads the page itself. For an address that begins with cloneAddress
    /// as written and has no query or fragment: what images find for its path, as the address spells it, undecoded.
    /// For anything else, an address that isn't absolute included: 404 with no content.
    /// Throws ArgumentNullException when method or address is null.
    public Memoria.ToDo.Shared.Tasks.PageImage? Answer(string method, string address, bool forMainFrame);
}
```

The Task list's project gains references to Tasks' and Rendering's, which the [module map](../modules.md#module-map) allows. Each screen opens through the platform's [screen opener](platform.md#screens-open-through-one-opener-the-composition-root-supplies), as Add and Configure do.

**Decided by the user for [delivery step 9](README.md#delivery-backlog): the Task list publishes the widget's top tasks, as `ITopTasks` below**, so "open, in rank order" and "a title as plain text" keep one home on the phone, beside the list that shows the same tasks, and the map doesn't change.

Proposed for [delivery steps 7, 8, and 9](README.md#delivery-backlog), each a decision to confirm. `ITaskViewScreen` gains a `Show` that names a task, for the widget, and the banner, for updates:

```csharp
namespace Memoria.ToDo.Android.TaskList;

public interface ITaskViewScreen
{
    // Show() and ResolveSwipesLeft as in step 4.

    /// Opens Task View with the task expanded and scrolled into view, clearing the search when it hides it,
    /// expanding its group when it's collapsed, and showing resolved tasks when it's resolved. A task that no longer
    /// exists opens the list with the missing-task message. Throws ArgumentException when taskId is null or empty.
    void Show(string taskId);

    /// Shows banner at the top of Task View in place of the one shown, or removes it when null. It stays
    /// across Task View's closing and opening until replaced. Callable from any thread.
    void ShowBanner(TaskViewBanner? banner);
}

/// A message at the top of Task View, with one action. A tap on the action calls Act on the UI thread.
public sealed record TaskViewBanner(string Text, string? ActionLabel, System.Action? Act);

/// An open task as the widget shows it: its ID, and its title as plain text, with its mentions' current text.
public sealed record TopTask(string Id, string Title);

/// The open tasks in rank order, for the home-screen widget.
public interface ITopTasks
{
    /// The first count open tasks in rank order, or fewer. Throws ArgumentOutOfRangeException when count
    /// isn't positive, and the store's exception when the tasks can't be read.
    System.Collections.Generic.IReadOnlyList<TopTask> First(int count);

    /// Raised, on any thread, after the tasks or the contacts change.
    event System.EventHandler? Changed;
}

public static class TopTasks
{
    /// Reads the open tasks from tasks, and their mentions' text from contacts.
    /// Throws ArgumentNullException when an argument is null.
    public static ITopTasks Create(
        Memoria.ToDo.Shared.Tasks.ITasks tasks,
        Memoria.ToDo.Shared.Contacts.IContacts contacts,
        Serilog.ILogger logger);
}
```

A banner with no action has both `ActionLabel` and `Act` null; one without the other throws `ArgumentException`. `Create` also takes Contacts, for the [mentions](#mentions-show-each-contacts-current-details), so step 8 replaces step 5's declaration, with its callers adapted. Its other arguments are step 5's, in the same order:

```csharp
public static class TaskViewScreen
{
    /// As step 5's Create, and also shows each mention with its contact's current text from contacts, offers
    /// contacts by alias in the search box, and matches search words that name a contact, showing and
    /// matching again when the contacts change. Throws ArgumentNullException when an argument is null.
    public static ITaskViewScreen Create(
        Memoria.ToDo.Shared.Tasks.ITasks tasks,
        Memoria.ToDo.Shared.Contacts.IContacts contacts,
        Memoria.ToDo.Shared.Tasks.ITagOrder tagOrder,
        Memoria.ToDo.Shared.Tasks.ITagColors tagColors,
        System.Func<IDescriptionWebView> webViews,
        IDefaultBrowser browser,
        Memoria.ToDo.Android.TaskEditor.IAddScreen add,
        Memoria.ToDo.Android.TaskEditor.IEditScreen edit,
        Memoria.ToDo.Shared.Sync.ISyncService sync,
        System.Action openSettings,
        System.TimeProvider time,
        Memoria.ToDo.Android.Platform.IScreenOpener screens,
        Serilog.ILogger logger);
}
```

The Task list's project gains a reference to Contacts', which the module map allows. The search box's ["@" list and matching](#search-narrows-the-list) add nothing more to the Task list's public interface: Task View uses the Task editor's `ContactAliasList` and Contacts' `ContactSearch`, with the contacts `Create` takes. Decided by the session, each a decision to confirm: the banner sits under the top app bar, above the status line; a tap on a mention in a title does nothing, as on the desktop; and Task View logs a banner's action at Information.

Proposed for [delivery step 10](README.md#delivery-backlog), each a decision to confirm. This is built:

- **`Show(taskId)` expands a collapsed group in place of clearing the tag filter**, as its comment above says; the tag filter goes away.
- **`Create` keeps its arguments.** `tagOrder` now orders the groups, through Tasks' [tag groups](../tasks.md#both-task-views-group-tasks-through-one-rule), and `tagColors` colors each heading's chip.
- **The web view reports a long press on a link**, so Task View can show a mention's [card](#a-long-press-on-a-mention-shows-the-contacts-card). The common interface gains one event, which the composition root's [web view](../../../src/Android/App/DescriptionWebView.cs) raises, and UX tests' fake raises by hand:

```csharp
namespace Memoria.ToDo.Android.TaskList;

public partial interface IDescriptionWebView : System.IDisposable
{
    // CloneAddress, Show, LinkClicked, and Failed as above.

    /// Raised with the address of a link the user long-pressed. The web view then neither selects the link's
    /// text nor opens anything.
    event System.EventHandler<string>? LinkLongPressed;
}
```

Proposed for [delivery step 12](README.md#delivery-backlog), each a decision to confirm. The web view reports a tap on an image, and `Create` takes a second factory, for the [image viewer's](#a-tap-on-a-descriptions-image-opens-it-full-screen-to-zoom) web view. The composition root makes both from its one web view class, and UX tests' fake raises `ImageTapped` by hand. The viewer reuses `IDescriptionWebView`, since it needs `CloneAddress`, `Show`, `Failed`, and the view; it never raises the link and image events, as its page has no link and Task View ignores a tap there:

```csharp
namespace Memoria.ToDo.Android.TaskList;

public partial interface IDescriptionWebView : System.IDisposable
{
    // CloneAddress, Show, LinkClicked, LinkLongPressed, and Failed as above.

    /// Raised with the address of an image the user tapped once, when the image isn't inside a link.
    /// The web view opens nothing itself.
    event System.EventHandler<string>? ImageTapped;
}

public static class TaskViewScreen
{
    /// As step 8's Create, and also opens a tapped image of the clone full screen, in a web view from imageViews,
    /// which fills its space and zooms by pinching. Throws ArgumentNullException when an argument is null.
    public static ITaskViewScreen Create(
        Memoria.ToDo.Shared.Tasks.ITasks tasks,
        Memoria.ToDo.Shared.Contacts.IContacts contacts,
        Memoria.ToDo.Shared.Tasks.ITagOrder tagOrder,
        Memoria.ToDo.Shared.Tasks.ITagColors tagColors,
        System.Func<IDescriptionWebView> webViews,
        System.Func<IDescriptionWebView> imageViews,
        IDefaultBrowser browser,
        Memoria.ToDo.Android.TaskEditor.IAddScreen add,
        Memoria.ToDo.Android.TaskEditor.IEditScreen edit,
        Memoria.ToDo.Shared.Sync.ISyncService sync,
        System.Action openSettings,
        System.TimeProvider time,
        Memoria.ToDo.Android.Platform.IScreenOpener screens,
        Serilog.ILogger logger);
}
```

The Android-only `View`'s comment becomes "The view that shows the page: as tall as the page for a description, and filling its space for an image." Nothing else in the Task list's public interface changes for step 12: the description's height, mention links, and returning from Edit change only code behind it.

## Failure modes

- **The web view can't start, or a move, resolve, reopen, or delete can't be saved, or an edit's images can't be removed**: Task View handles it as the [desktop does](../desktop/task-list.md#failure-modes), including several failures at once (`AggregateException`) and a saved change whose notice failed (`NoticeFailedException`), with the words both apps share from the [shared platform](../modules.md#both-apps-word-and-log-a-failed-store-call-the-same-way) and [Tasks](../tasks.md#public-interface). Decided by the session, each a decision to confirm: the message shows in a line under the top app bar, as Add's does. When the web view fails, the line says "Descriptions can't show formatted: " and the reason, and the expanded task shows its description as plain Markdown text. The next time Task View starts, it tries a new web view again.
- **The description page itself fails to load**, through a network error or an HTTP error status for the main frame: the web view raises `Failed`, and Task View handles it as a failed web view, above. Decided by the session, a decision to confirm: for an HTTP error the reason is "The description couldn't load (HTTP " and the status, then ").", such as "The description couldn't load (HTTP 404).", so the message line and Task View's Error entry name the status. A network error keeps Android's own description as its reason. An image that doesn't load fails nothing: only the page's own load counts.
- **No app can open a web link, or the app picker can't start**: the message line shows the browser's reason, Task View logs the failure at Error, and the list stays as it is.
- **A sync started from Task View fails**: the status line shows the error.
- **`tags.json` can't be read, or has a newer version**: the groups come in alphabetical order, as [Tasks](../tasks.md#failure-modes) says, and the list still loads.
- **A long-pressed mention's contact isn't found**, such as when it was deleted or two contacts share its alias: no card shows, as on the desktop, and Task View logs it at Debug. The mention already shows its stored text.
- **The image viewer's web view fails, or its page doesn't load**, proposed for [step 12](README.md#delivery-backlog): the viewer closes, and the message line says "The image can't show: " and the reason, as for a failed description. Task View logs it at Error. The description stays as it was. Decided by the session, a decision to confirm.
- **A tapped image is missing from the clone**, such as when a sync removed it meanwhile: the viewer opens on its black background with nothing in it, and Back closes it. Only the page's own load counts as a failure, as for a description. Decided by the session, a decision to confirm.

## Ruled out

The options below were considered and rejected, grouped by decision.

- Opening Teams links:
  - **Always use the default handler**: a personal browser can take the link instead of work-profile Teams.
  - **Put the Teams rule only in the composition root**: the Task list's unit tests couldn't check the routing through its browser interface.
  - **Put the Teams rule in shared Rendering**: the desktop doesn't need Android's app picker.
  - **Launch Teams directly in the work profile**: an ordinary app cannot override the organization's profile boundary.
- Resolving and deleting:
  - **A checkbox and buttons, with no swipes**: offered, and not chosen.
  - **A confirmation dialog before each delete**: a tap more for every delete, while Undo already guards against a mistake.
- How a drag starts, now that a long press selects text:
  - **A long press on a card's empty space starts a drag; on text, it selects**: hidden, since a card whose title fills its width has little empty space to press, and the same gesture does two things by where it lands.
  - **A long press on a collapsed title starts a drag; selection and cards work only in an expanded task**: a title couldn't be copied, nor a card shown, until the task is expanded.
- Keeping Undo in reach:
  - **The same bar, with the floating Add button moved above it while it shows**: the button would jump each time a task is deleted, and the bar would still have no background of its own.
- Starting a sync by hand:
  - **A Sync button in the top app bar**: offered, and not chosen.
  - **Both pulling the list down and a Sync button**: offered, and not chosen.
- The order of the tags:
  - **Decided when the Android app is built**: the user wants one order everywhere now, set on the desktop.
- How Task View narrows tasks by tag:
  - **The tag chips beside the groups**: two ways to narrow by tag on a small screen, and the user asked that the groups replace the chips.
- How long a group stays collapsed:
  - **Until Task View closes, as on the desktop**: the phone's Task View closes each time Edit opens, so every edit would expand all groups again.
- How tasks stand apart:
  - **A thin line between tasks**: easy to miss between multi-line titles and an open description.
  - **Alternating background shades**: competes with the tag chips' and mentions' colors.
- How the contact card shows:
  - **A popup beside the mention, as on the desktop**: cramped on a phone, and a mention near the screen's edge leaves it little room.
- Where the contact card's rules live; you chose [Contacts](../contacts.md#both-apps-show-a-contacts-details-through-one-rule), labels included, on November 30, 2026:
  - **Contacts publishes the rules, and each app keeps its labels**: the phone would hold a second copy of about 15 labels, which change together.
  - **The phone's card shows its own, smaller content**: the common fields and each value's text would have two homes, and the cards would drift apart.
- How much the phone's card shows; you chose the common fields only on December 1, 2026:
  - **A "Show all details" button that shows every field**, as holding Ctrl does on the desktop: a second level of detail you didn't want on the phone.
- How text is copied:
  - **A Copy item that copies a whole title or description**: the user asked to select from a word, so part of a text can be copied.
- How a configured phone reaches Configure:
  - **A second app shortcut, "Settings", beside "Add task"**: few users find long-press shortcuts.
  - **A second icon in the app list that opens Configure**: the phone would show two icons for one app.
- Sharing native controls:
  - **Keep every public interface Android-independent and draw controls in each module**: duplicates the tag-chip controls and prevents replacing the web view in UX tests.
  - **Share chip data only**: still duplicates the native drawing code.
- Whether a banner can be closed:
  - **Also a "Later" button, which hides the banner until the next day's check**: the banner would gain a second action, and Shell would have to remember the choice.
- Where the widget's top tasks come from:
  - **Shell reads Tasks and Contacts itself**: Shell would gain three edges in the map, Tasks, Contacts, and Rendering, and hold rules the Task list also holds.
- Whether step 8 includes "@" in the search box:
  - **Leave it for a later row**: searching for a contact's name works without it, but the phone would differ from the desktop.
- Where the web view's request rule lives, and how it's checked:
  - **The whole Android web view moves into the Task list, with a test on a real WebView that runs only in the Linux emulator job**: it checks Android's own behavior, but only in the cloud before a release, and moves Android adapter code out of the composition root.
  - **Fix the web view only, with no automated test, and you check it on the phone**: nothing would stop the rule from breaking again.
- Leaving an unsaved edit:
  - **Ask before discarding, with no Undo**: adds a tap and differs from the desktop.
  - **Save on Back**: saves a change the user meant to discard.
- How the web view finds a tap on an image:
  - **Rendering wraps each image in a link to itself**: the desktop's page would change too, and in its edit Preview, where the user drags an image's corner, a click would open a link.
  - **A script on the page**: Rendering's [rule](../rendering.md#the-web-view-runs-no-scripts-and-loads-images-only-from-the-clones-address) runs no script.
- How the description's height is measured:
  - **Set the height to zero before each page**: the list would jump on every expand, and the height would still be rounded from the page's units.
  - **A script that reports the page's height**: no script runs.
  - **A new web view for each expanded task**: every expand would wait for a web view to start, which [one web view](#one-web-view-starts-the-first-time-a-task-expands) avoids.
- How a mention in a description becomes long-pressable:
  - **The web view finds the mention under the finger**: Android's web view tells only what link or image lies under a point, not what text, without a script.
- Which context the description's web view is made with:
  - **Task View's screen, in place of the app's**, so Android's text selection menu takes the screen's theme: the web view factory would need the screen, a change to `Create`'s arguments, for a problem nobody has seen.
- What shows a tapped image full screen; you chose a second web view on November 30, 2026:
  - **A native image view, with pinch and pan code of our own**, on Android's `ScaleGestureDetector`: it could feel like a photo app, but at about 200 lines of code to keep, and `Create` would take the request rule so Task View could read the image's bytes.
  - **A zoom library, such as [Subsampling Scale Image View](https://github.com/davemorrissey/subsampling-scale-image-view) or PhotoView**: a photo app's feel for little code, but a new dependency with no maintained .NET binding, so the repository would keep a binding project for it. Images are at most 1 MB, so its tiling of huge images isn't needed.

## Open questions

None.
