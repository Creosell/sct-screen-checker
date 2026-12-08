# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

---

## [1.5.2] - 2026-12-08

### Added
- The TV check box follows the device configuration: when the specification states `IsTV: true|false` (the Report Generator answers it as `spec_is_tv` of the evaluation), selecting the configuration checks or clears the box and locks it; a configuration without the key clears and unlocks it. When the new state drops a measured white point the operator is asked first (the point is deleted on yes, the previous configuration stays on no). The Report Generator evaluates by the flag of the configuration, so the choice makes one specification check; a configuration without the key is checked with the flag of the box, then the box is cleared and checked again. Needs the Report Generator that answers `spec_is_tv`, an older one leaves the box as it was
- The analyzer model is read from the product type the SDK reports (`CAType`) instead of being fixed by the SDK in use: CA-210 (CA-SDK, like the CA-310) and CA-510 (CA-SDK2, like the CA-410) are recognized and shown by name (`ColorAnalyzerModel.CA210`, `CA510`, `ColorAnalyzerModelExtensions.FromCaType`); an unreadable or unknown type keeps the model of the SDK, so nothing changes for the CA-310 and CA-410. Frequency and sync modes, and the wording of the error texts, follow the SDK family (`GetFamily`). The type string is written to the log. Not tried on a real CA-210 or CA-510

### Changed
- The log is `logs/screen_checker.1.log` (older ones `.2` and `.3`): a run and every megabyte start a new file and the oldest is deleted, instead of one `app_*.log` per run (the last ten kept)
- Everything that was written with `Debug.WriteLine` or `Console.Error` (settings, the registry of the analyzers, the release of COM objects, command errors) goes to the application log too, so it is not lost outside a debugger

### Fixed
- The badge with the remark of the white point stayed on the measurement page when the TV check box was cleared, although its button was hidden: the badge is hidden with the button (`WhiteSpecBadgeStyle`, covered by `WhiteBadgeTests`)

---

## [1.5.1] - 2026-12-03

### Fixed
- The attention strips of the Results and Specification lists ignored a row that showed only a sliver at the edge: a row now counts as out of view when less than half of its height shows (`ScrollAttentionBehavior.Classify`, covered by tests)
- A menu or a tooltip opened again before its previous popup was unloaded (the popup fades out) kept the shrink of the window of the first opening: `UiScaled` read it only when the element loaded and now reads it every time the menu or the tooltip opens. It also made `EveryPopup_IsDrawnAtTheScaleOfThePage(800,450)` fail whenever another layout test ran before it
- The Zero Calibration button no longer jumps when the analyzer connects or is calibrated. The analyzer card changes its content between two lines (not connected) and three lines (connected), so the row of the button grew and the button, centered in it, moved. The card now keeps the height of its tallest state through a hidden zero-width placeholder, so only its width animates

### Added
- The Upload reports button breathes amber with the label "Nothing new" when no report was waiting for upload (it used to breathe green as if something was uploaded): `IUploadService.UploadReportsAsync` returns `UploadOutcome` (`Uploaded`, `NothingToUpload`, `Failed`) instead of `bool`; the amber `FeedbackWarn` and `FeedbackGlowWarn` colors are defined in both themes, the label is in English, Russian and Chinese. The Create report button does the same with the label "No data" when the generator finds no measurement data (exit code 2); that entry of the log is now information instead of a warning

### Changed
- The specification check after a measurement is much faster: the Report Generator runs once as a server (`--evaluate-server`, needs the Report Generator that has it) and answers one line per request instead of a new process (interpreter start and imports, about 0.3 s) after every measurement. With an older Report Generator the check runs as before
- The plausibility check of a measurement compares the coordinates with the typical red, green, blue and white coordinates of the selected specification (`Red_x`/`Red_y` … `White_x`/`White_y`, `typ`) instead of the fixed sRGB ones; the tolerance (0.15) is the same. They are taken once per configuration from the first specification check after it is chosen, and dropped when another one is chosen. The sRGB primaries stay as the fallback (no specification, the check not answered yet, a specification without all eight values)
- A change of the interface size resizes the window in both directions: it grows as before and now also shrinks in proportion to the scale (within the smallest size and the work area) instead of leaving a large empty room; a maximized window is not touched; the window is also moved up and left so that it does not stick out under the taskbar or beyond the right edge of the screen
- Settings shows a warning to the right of the interface size when the screen is too small for the chosen size (the window already fills the work area and the interface is shrunk to fit instead of growing), in English, Russian and Chinese
- The text of the "Channel mismatch" dialog is simple and says what the two numbers are: "This analyzer was last used on channel N, but it is now set to channel M" (the first number is the channel confirmed last time, kept in the registry of the analyzers, `analyzers.json`; the second is the channel the analyzer is set to now). The Russian text spoke of "the probe worked on" and "selected in the device" and called the current channel "the probe's channel"; the buttons are now "Keep current channel N and save it as the last used" (the channel the analyzer holds now goes to the registry) and "Set the last saved channel N" (the registry value is written to the analyzer), in English, Russian and Chinese. The behaviour is unchanged
- The "Channel mismatch" dialog shows the user-defined name of both channels, e.g. "channel 5 (Line 2)" and "channel 3 (Lab TV)": the name of the probe channel is read from the analyzer, the name of the last confirmed one is kept in `analyzers.json` (new optional `LastChannelName`, files without it still load; the name is dropped when the channel is changed in the settings). The buttons of the dialog wrap a long caption instead of cutting it
- The confirmation of saving (remarks against the specification) is a table instead of a list of long sentences, `SaveConfirmationWindow`: the remarks of points measured fewer than three times come first as "Measure again before saving" (the points with their attempts, the parameter, the value and the bound it misses), the others are a quiet list below with a dot of the color of the status (red outside min/max, amber below typ), without the points and the attempts: the parameters of the specification that stay out of it; the x and y of one color that miss the same kind of bound are one line, e.g. "White (x / y)"; "Not all measurements have been taken" is a note above. `IDialogService.ShowSaveConfirmation` replaces the text question, `SpecSummaryViewModel.BuildSaveConfirmation` replaces `BuildSaveWarning` and `DescribeProblems`
- The message, error and choice dialogs look like the confirmation of saving: a bar on the left of the text in the color of the kind (red for an error, yellow for a warning, for a Yes/No question and for the channel choice), the first short line (up to 80 characters) in bold as the title and the rest quieter below it; a long system message stays plain text. `IDialogService.ShowMessage` is replaced by `ShowError` and `ShowWarning`, which set the kind. The "Channel mismatch" dialog has a heading and two equal buttons, each with the choice in bold and what it does under it ("Keep 99 (Name)" / "Return to 98 (Name)"), so the captions no longer wrap; the first line of the text and of a button is its title, the second its explanation (`DialogText`). The confirmation of saving takes the same bar for the note "Not all points are measured" and drops the warning sign before "Measure again before saving"
- The device configuration button no longer shows a tooltip on hover; a long configuration name is still cut with an ellipsis on one line

## [1.5.0] - 2026-11-27

### Added
- Interface size in Settings: "As in system" (the default, also when the settings file has no value) or 125%, 150%, 175%, 200% on top of the display scale of Windows. The whole interface (the window, the pages and the dialogs) is drawn larger at once, without a restart, and the choice is stored in `appsettings.json` (`interfaceScale`; a missing or unsupported value is the size of the system). A window that would not fit the screen at the chosen size is shrunk in proportion by `MinimumSizeViewbox`. The layout tests audit every size of the list on every connected display at every display scale, in all languages

- The log of the work of the application runs in every build, not only in Debug: one timestamped line per event (mouse and keys, clicks, selections, the length of a typed text (never the text itself), windows and menus, every property change of the view models, every call of a service with its arguments, result and time, every command, unhandled exceptions and failed bindings) in `logs/app_yyyyMMdd_HHmmss.log` next to the application; the last ten runs are kept. The first line names the version, Windows and the folder
- The maximize button of the title bar shows the restore icon (two squares) and the tooltip "Restore" while the window is maximized, and the maximize icon otherwise

### Fixed
- A point that takes part in a failed composite check (the gamut) but has no remark of its own (red and blue at their typical coordinates) showed the attempts counter, yet its repeated measurement replaced the first one and the counter stayed at 1/3. Such a point starts the series of attempts now, by the same rule that shows its counter (`SpecEvaluation.HasRemark`)
- A window that is shrunk to the room (a large interface size or display scale on a small screen) no longer leaves a strip above and below, or at the sides, filled with the background: the page takes the room that the proportion of the design size leaves free
- Drop-down lists, context menus (the list of device configurations) and tooltips are drawn at the interface size of the settings: they are windows of their own and did not take the scale of the window (the lists of a drop-down and the submenus of the device configuration menu are drawn at that size once, not twice)
- Save in Settings reset the stored theme to dark (the file was rewritten without it); it keeps the theme and the interface size now

### Changed
- The Results table uses the width of its tab: the x, y, Lv and T columns share the free room (at least 42, 42, 48 and 45 px, at most 120 px each, so the values stay close enough to be read along a row) instead of staying 45 px wide in a wide window; the header is as wide as the list, so a scroll bar does not shift it. The Russian header "Поп." is spelled out as "Попытки". The layout test checks the table at five window widths and two heights in every language
- The Device info panel is called "Specification" ("Спецификация", "规格"), and its verdict chip no longer repeats it: "Spec: PASS" is "No issues", "Spec: WARN" is "Warning", "Spec: FAIL" is "Fail", the verdict before every point is measured is "No issues yet" (in Russian "Замечаний нет", "Внимание", "Провал", "Замечаний пока нет")
- The Specification table keeps the value and the bounds of a check next to its name in a wide window (the name takes at most 360 px) instead of pushing them to the far edge of the panel. A layout test shows the measurement page in windows up to 4 times the smallest one in every language
- The window keeps within the screen at any display scale: its smallest size and its starting size are the design size 1100x600 but never more than the work area, and the page is shrunk in proportion (`MinimumSizeViewbox`, never enlarged) when the room is less than the design size. A full HD display at 200% leaves 960x520, at 300% 640x347: the window used to be larger than the screen and part of the page was out of reach, now the whole page is on the screen, drawn at 87% and 58% of the layout
- The application is Per-Monitor DPI aware (v2, `app.manifest`): it is drawn at the display scale of the monitor it is on and redrawn when moved to another monitor, instead of being a picture the system scales up and blurs
- The window takes the size limits from the monitor it is on, not from the primary one, and asks again when it is moved to another monitor (the monitors differ in resolution and in display scale)
- Debug: `--ui-scale=N` (0.5 to 4) draws the interface N times larger than the setting says, to see what a display with that scale shows without changing the settings of Windows
- The Device info table lets the name of a metric wrap to a second line instead of keeping a minimum width of 120 px: in Chinese the name of the metric was cut by the value next to it. The left and the right block of the page share the width 47/53 (was 45/55) so the results table keeps its air in Russian
- The device configuration button shows the whole name in its tooltip
- Layout tests (`Category("Ui")`): the real main window, the measurement and settings pages and every dialog are drawn at the smallest window size in English, Russian and Chinese with the longest data and audited for cut, overlapping and covered texts, texts that run out of their area and dialogs taller than a screen. The tests export before/after pictures when `SCT_UI_SHOTS` names a folder
- The x, y, Lv and T columns of the Results table are 5 px wider (45, 45, 45 and 50 px), so the values with the longest text (the luminance of the black point, `0.0729`) are no longer cut off
- The simulated analyzer of the Debug build takes `--channel-name=NAME` to try a channel name of any length

### Fixed
- The maximized window covered the taskbar and went 10 pixels beyond the monitor on every side, so the title buttons were partly off the screen: it takes the work area of its monitor now (a window without a frame, answered to the system in `WM_GETMINMAXINFO`), and returns to its size when restored
- The message dialog (the confirmation of saving lists every remark of the specification) was as tall as its text, up to 1450 px, and pushed its buttons off the screen: it is 900 px at most now, the message scrolls and the buttons stay in view
- The Results table is shown whole in every language at the smallest window: the Tries column takes the width of its longest text (the header in Russian and Chinese, `99/3` for a point measured many times) instead of a fixed 50 px, and the cell margins are tighter, so the column no longer runs under the scroll bar of the list in Russian
- The user-defined channel name on the analyzer card is no longer cut off with an ellipsis: the card has three lines now (the model, the channel with its name in the small type of the serial number, the probe serial number), and the channel line fits the longest name in every language. The analyzers store the name in up to 10 characters (CA-SDK2: `ChannelID` is 10 characters at most); a longer text is trimmed with an ellipsis and stays in the tooltip
- The "Channel mismatch" dialog came up at the calibration again and again: the channel changed in the settings was written to the analyzer and to `appsettings.json`, but not to the registry of the analyzers, so the registry kept an old channel while the probe held the new one. The channel is a property of the probe and lives only in the registry of the analyzers now (`analyzers.json`): it is no longer kept in `appsettings.json` (an older file with it is still read, the key disappears at the next save), the channel of the probe used last is shown at the start, a channel chosen in the settings is stored in the registry (the field is editable only while the analyzer is connected), and the calibration warns only when the probe holds another channel than the registry says

## [1.4.4] - 2026-11-25

### Added
- The Results tab follows the measurement: when a measurement of a point ends, its row scrolls into view (with the next row below it) and breathes as a translucent green or red plate with the timing of the glow of the measurement button. A breathing strip at the top or bottom edge of the list (amber: below typ, red: rejected or outside min/max) tells that rows with a remark are scrolled out of view in that direction; a point whose remark is left with the expected three attempts no longer asks for attention. The device info table has the same strips, but they breathe only three times when they appear or change their level and then rest, as its remarks stay until they are fixed
- The Chinese interface is set in Microsoft YaHei UI and is larger (the labels and values two points, the base size of the pages stays) so the hanzi stay readable; the font and the type scale are resources now (`AppFontFamily`, `AppFontSize`, `FontSizeCaption|Body|BodyLarge|Emphasis` in `FieldStyles.xaml`) that `Resources/Typography.zh-Hans.xaml` overrides when the language is switched

### Changed
- The attempts of a point are kept only from its first measurement with a remark against the specification (a value below typ or outside min/max). Until then a repeated measurement replaces the earlier one, so a measurement taken with the probe at a wrong point can no longer outrank the right one as the "best" attempt. The measurement with the first remark replaces the held one and starts the series of the point; the next measurements are added to it and the report generator picks the best as before. The series lasts until the device is changed; a point that never deviated is saved without the `Attempts` list in the JSON.
- The report upload runs the Nextcloud CLI through the same process runner as the report generator: the arguments are passed as a list (no hand-made quotes), the output of the CLI is read as UTF-8 and the unused `-f` flag of the `upload` action is no longer passed. The error text of a failed upload is the output of the CLI as before. Needs the Nextcloud CLI 1.1.1, which writes its output in UTF-8
- After a successful upload the archive is moved to `uploaded_reports` and the result files are deleted through the file system abstraction like the rest of the service

### Fixed
- After the channel was changed in the settings, the card of the analyzer showed the name of the previous channel and the report header (`Colorimeter`) kept the previous channel and name: the change was announced before the channel was written to the analyzer. The change is announced after the write now, and a confirmed analyzer reads the channel and its user-defined name again
- A measurement whose iteration failed (an error of the analyzer in one of the repeated readings) counted that iteration as zero in the average, so the brightness and the coordinates came out too low. The average is taken over the successful iterations only; a measurement where no iteration succeeded is reported as invalid instead of being recorded as zeros

## [1.4.3] - 2026-11-25

### Added
- The user-defined channel name stored in the analyzer (`ChannelID`, CA-310 and CA-410) is shown on the device card after the channel number (`Channel 2 (Lab TV)`) and saved as `ChannelName` in the `Colorimeter` object of the measurement JSON; omitted when the name is empty.
- Errors of the analyzer SDKs are shown as a localized text (English, Russian, Chinese) that names the cause and the action, followed by the model and the code (`[CA-410 · 523]`), instead of the English string of the SDK. Every error code of CA-SDK2 (CA-410) and CA-SDK (CA-310) has a text (`Services/AnalyzerErrorMessages.cs`); the wording follows the connection of the analyzer (CA-310: probe, body, USB to the PC; CA-410: the probe on USB), for example the zero calibration of the CA-310 asks to turn the probe ring to 0-CAL. The CA-310 code is read from the low word of the HRESULT of the COM error object (not yet checked on a real CA-310); a code without a text shows the text of the SDK.

### Fixed
- The Chinese interface texts were reviewed: wrong translations are corrected (green `G.格林`, "Clear results", the Save button, "fields", "culture"), the terms and the punctuation are unified.

## [1.4.2] - 2026-11-24

### Changed
- The companion programs are started under their new names `Report Generator.exe` and `Nextcloud CLI.exe` (they were `ReportGenerator.exe` and `Nextcloud_CLI.exe`); the names live in one place, `Services/ExternalApps.cs`. Needs the Report Generator and the Nextcloud CLI delivered by the SCT Updater as `app` packages (the launcher of the new package carries the new name)

### Fixed
- The Upload reports button no longer refuses to start when no device configuration is selected: the device name, the order and the date come from the archived report names, so the check was a leftover

## [1.4.1] - 2026-11-23

### Added
- **Simulated color analyzer** for the Debug build (`Screen Checker.exe --simulate[=ca410|ca310] [--scenario=ok|retry|fail|reject|uniformity] [--probe-sn=NUMBER]`): the real interface can be driven without a device, with the delays, statuses and events of the real analyzer and the values of a real TV batch. The scenarios show a point that is bad at the first attempt and better at every repeat, points that stay bad, a measurement refused by the validation and a point too dim for the brightness uniformity. The code is in the Debug configuration only

### Changed
- The measurement JSON keeps the values as the analyzer gave them, cut at ten fractional digits, instead of rounding x and y to 3 decimals, the luminance to 1 (black: 8) and the temperature to 0. The rounding of the coordinates changed the gamut coverage computed by the report generator by 0.05-0.2 percentage points on average (up to 0.5) on a real batch
- The Results table and the tooltips show the values with the precision of the report verdict (luminance 0 decimals, luminance of the black point 4, coordinates 3, temperature 0), so the number on the screen is the number the point is accepted by

## [1.4.0] - 2026-11-17

### Added
- **Russian** as the third interface language (`StringResources.ru.xaml`, `Resources.ru.resx`); the names of the measurement points agree with the word "point". Texts of the interface that were written into the pages (window buttons, units, range messages, "n/a") are resources now, and `LocalizationResourcesTests` keeps the keys and format placeholders of all languages in step
- **Konica Minolta CA-410 support** through CA-SDK2 (`CASDK2Net.dll`, x64): connection, zero calibration, channel selection and measurements. The CA-410 is connected directly to the measuring probe, so only the probe serial number is available. The legacy CA-310 (COM) driver is kept as a fallback; the device family is detected automatically during zero calibration (CA-410 first, then CA-310)
- Zero calibration reads the active channel from the probe instead of overwriting it with the Settings value; the confirmed channel is saved to the settings
- `analyzers.json` next to the executable remembers the last confirmed channel per probe serial number. When the probe channel differs from the remembered one, a dialog lets the inspector pick either of the two; closing it cancels the calibration
- Device card in the measurement view: model, active channel and probe serial number (shown only after the channel is confirmed) with a single state dot (gray - not connected, amber - connected, green - connected and calibrated) and a full state tooltip, replacing the separate Connected/Calibrated texts. Before the channel is confirmed the card shows a dimmed "No analyzer / Press Zero Calibration" hint or "Calibrating…" instead of empty placeholders; switching between the states is smooth (old content fades out, the card eases to the new width, new content fades in) and the amber dot gently breathes while the analyzer is calibrating
- Measurement speed (Slow / Fast / Auto) and synchronization mode settings, applied during zero calibration. Defaults: Slow and Universal. Sync modes: NTSC, PAL, EXT, UNIV, INT (frequency field shown only for INT) and, for the CA-410 only, MANUAL (integration time field shown only for MANUAL). The list and the value ranges follow the connected analyzer (INT 40-200 Hz on the CA-310, 0.5-240 Hz on the CA-410; MANUAL 4-4000 ms); a stored setting the connected analyzer does not support is replaced by UNIV with a log message. The CA-410 driver translates Auto to its native value (3), which differs from the CA-310 (2)
- **Attempts of a point**: every accepted measurement of a point is kept as an attempt (no limit) and the point holds the best one; a measurement rejected by the analyzer validation is not an attempt and leaves the earlier attempts untouched (only the button turns red, its specification badge is hidden). The best attempt is chosen only by the report generator (`ReportGenerator.exe`, the one place that ranks the attempts): the best status first, then the higher luminance (the red/green/blue points: closer to the typical coordinates; the black point: the lower luminance, the darker the better), without a specification the brightest; until it answers the application shows the latest attempt. The Results table, Device info, the badges and the saved file use the best attempt; the saved JSON carries all attempts of a point measured several times in an optional `Attempts` list (`x`, `y`, `Lv`, `T`, `Best`). The new **Tries** column of the Results table shows a dash until an attempt of the point had a remark against the specification, then `N/3` (amber below three attempts, green from three or when the specification check has no remark about the point any more, e.g. the second attempt fits). The log line of a remark names the point and the attempt (`Center: Brightness 251 < min 290 (attempt 1)`), outside min/max it adds that repeating the measurement is recommended
- **Specification check while measuring**: after every accepted measurement (and on a configuration or TV change) the application runs `ReportGenerator.exe --evaluate -` (about 0.35 s, in the background, 5 s timeout) with the device JSON on stdin, so the rules of the live check and of the final report are the same. The **Device info** panel next to the log lists the metrics of the selected configuration (brightness, uniformity, contrast, temperature, gamut, ΔE) with value, spec and a status color, a verdict chip (`Spec: FAIL / WARN / PASS / no issues yet`) and the number of measured points; the rows of metrics whose points are not measured yet stay gray. A measurement button gets a badge (amber exclamation mark - below typ, red cross - outside min/max) with a tooltip about its single-point checks (coordinates, brightness, temperature, the darkest uniformity point); the badge is hidden while the point holds no accepted measurement. New deviations are also written to the log. Saving asks for confirmation when any value is outside the specification or below the typical one: the remarks are listed (the points with their number of attempts, "1 of 3"), with the advice to measure again when a point got fewer than three attempts. The check is skipped with a log line when the generator is missing, the specification is not found or the call fails
- Optional `Colorimeter` object (`Model`, `ProbeSN`, `Channel`) in the device JSON header, filled once after calibration; files without it keep the previous format

### Changed
- The block left of Device info has two tabs, with white headers, a purple line under the selected one and a thin light line on hover. **Results** is a table of all points (x, y, Lv, T of the accepted measurement, dashes otherwise) whose dot has the color of the point's button; a point that does not exist for the device (white for a non-TV) is hidden, a rejected measurement is tinted red (the reason is in the log). **Log** holds only events: calibration, serial number, rejected measurements with the reason, specification deviations, saving, reports and errors, left-aligned and colored by severity (amber - warning, red - error); the tab shows a red counter of warnings and errors added while it was not open. The "Measuring..." and per-point "Result for ..." lines and the welcome line are no longer written (the button state, the Results tab and the analyzer card show that); the log context menu got Copy log
- The application is built as x64; the CA-SDK2 libraries are not shipped: they are located in the installed CA-S40 package (registry install location, then the default folder) and the CA-410 driver is skipped when the package is absent
- CA-310 wrapper classes renamed to `Ca310*` (`ColorAnalyzerWrappers.cs` -> `Ca310Wrappers.cs`)

### Removed
- The Cancel button of the settings view (it only reloaded unsaved edits), replaced by Reset to default (measurement speed and sync mode back to Slow / UNIV; saved with Save)
- Hardcoded QA probe handling (serial number `08954195`, forced channel 1)
- The unused `autoConnectEnabled` setting (nothing read it); old settings files that still contain it load fine

### Fixed
- The dotted keyboard focus rectangle drawn around views and controls is removed in the whole application
- A picked value in the settings view is no longer left highlighted: the focus returns to the view when a list closes or when the click lands outside the inputs
- Feedback of the control buttons now that the log is on a hidden tab: Save results, Clear results, Create report and Upload reports breathe once, smoothly, green when their action succeeded and red when it failed or was canceled (a short inhale, the color is held for a moment with the outcome on the label: Saved, Cleared, Done, Uploaded, Failed, Canceled, and a twice as slow exhale); declining a confirmation dialog shows nothing. While a report is created or uploaded the button shows "Processing..." / "Uploading..." and stays clickable: a second click cancels the action (the generator or the upload CLI processes are killed), logs it and breathes red
- Message and confirmation dialogs are WPF windows instead of the native message box, so the feedback animation of a button no longer freezes while a dialog (for example the clear-results question after saving) is open
- The Save results button no longer looks disabled (greyed) while the clear-results question is open after saving: the command stays enabled and repeated clicks are ignored while it runs
- Saving asks one question: the "not all measurements have been taken" notice and the specification remarks are shown together in a single dialog instead of two consecutive ones
- The outcome label on a control button (Saved, Done, ...) stays through the whole exhale and then fades into the button's own text
- Saving results is disabled (the Save results button is inactive, like the measurement buttons without a serial number) until a device configuration is selected
- The underline of the serial number field and of the device configuration selector breathes quickly (about 1.6 s) green (the serial number field uses a separate line laid over its underline, so the hover and focus highlight of the field cannot hide it) when a serial number is applied or a configuration is chosen (red for a rejected serial number)
- Hotkeys: Ctrl+S saves the results (like the Save results button), Ctrl+R creates the report
- Closing the application with unsaved measurements asks for confirmation
- The Upload reports button shows how many reports wait for upload, for example "Upload reports (3)"
- The Log tab lists only warnings and errors with a compact time (HH:mm); the copied log text still contains everything with seconds
- In the confirmation dialogs the last paragraph (the question) is shown apart at the bottom
- The underline of the device configuration selector uses the same border and hover colors as the serial number field (it was black)
- The Language label in Settings reads "Language / 语言" in both languages, so it can be found which language is active
- The Settings page behaves like the Measurement page: Save and Reset to default breathe (green: saved or reset, red: a value was rejected or saving failed) with the outcome on the label, have the same rounded look, and Ctrl+S saves the settings
- The color temperature is never negative or zero: a measurement with such a sample (the CA-310 reports it when the color has no temperature) gets an undefined temperature like the CA-410 does, shown as `n/a` in the table and saved as `null`
- The **Tries** counter is also shown for the points of a check with a remark (the white and black points of the contrast, the points of the gamut), not only for the points whose own attempt had a remark
- A remark of a metric that comes from two or three points (the contrast from White and Black, the gamut from Red, Green and Blue) marks each of those points with the same badge as a remark of one point, and its tooltip names the points (`Contrast ratio 4789 < min 5000 (White + Black)`); the uniformity over nine points stays in the table only. A check of several points asks to measure again only when one of its points has fewer than three attempts and names the points with their counts; a point that already has three attempts is never asked again. For the metrics where lower is better (color difference, black luminance) the failing bound is the one the value is above (`ΔE 5 > min 4` for a spec of min 4, typ 3, max 2)
- The log lines of specification remarks are flat and do not repeat: no `Spec:` prefix (the severity of the line tells it), the point only when the metric does not already name it (`Center: Brightness (cd/m²) 251 < min 290 (attempt 1). Repeat the measurement`, `Red (x) 0.6 < min 0.612 (attempt 1). Repeat the measurement`), gamut names as `sRGB gamut area (CIE 1931)`; the report result lines carry their severity (no data: warning, failed: error) instead of a `Warning:` / `Error:` text prefix, and a rejected measurement names its point in the language of the interface with the attempt number
- The action buttons glow like the measurement buttons while they breathe, and Zero Calibration breathes too: green with "Calibrated" when the probe is calibrated and its channel confirmed, red when the connection or the calibration failed, a cancel when the channel dialog is dismissed
- The feedback animations are an attached behavior (`ActionFeedbackBehavior`, `Views/Behaviors`) that any element enables from XAML with a signal binding, so a page needs no code-behind for it; `ActionFeedbackSignal` moved to `Models`
- The save confirmation describes the problems in plain words: bullets like "White: Brightness (cd/m²) is 268, below the minimum 290 (measured once)" instead of "Brightness (cd/m²) 268 < min 290 (White, 1 of 3)", and simpler headers and hint
- The measurement buttons of the points glow green when a measurement is accepted and red when it is rejected (a colored glow around the button, so it works on the green, red and gray status colors of the buttons themselves)
- The feedback animations are a little more dynamic: the button breathing takes about 3.4 s instead of 4.6 s, the field underline 1.3 s instead of 1.6 s
- The counter on the Log tab is amber for unread warnings and red when any unread message is an error
- Ctrl+R no longer starts the measurement of the Red point (the quick keys of the points ignore combinations with Ctrl or Alt), so the Ctrl+R and Ctrl+S hotkeys work
- The unread counter of the Log tab shows "99+" instead of a larger number
- Debug builds trace everything that happens into `logs/debug_yyyyMMdd_HHmmss.log` (user input, interface events, commands, service calls with arguments and results, view model state changes, failed bindings and unhandled errors); Release builds carry none of it
- Dark and light themes: the **Theme** row in Settings (under Language; the label and the names Dark, Light, System follow the language of the interface, unlike the bilingual Language label) offers Dark (default), Light and System (the theme of Windows, read at startup and when the mode is chosen). A choice is applied at once and stored in `appsettings.json` (`theme`), Save and Reset to default do not touch it. The page and panel colors, texts, lines and status colors are theme dictionaries (`Resources/Themes/Theme.Dark.xaml`, `Theme.Light.xaml`) swapped at runtime together with the Material Design base theme, so dialogs, drop-down lists and tooltips follow the theme. The title bar stays dark in both themes; the navigation panel and the measurement buttons (no outline) follow the theme. In the light theme warnings and errors of the log are light colored plates with a color bar on the left and dark text
- Switching between the Measurement and Settings pages took 100-350 ms because the page was rebuilt each time (the DataTemplate of a ContentControl); both pages are now created once and switched by visibility (2-5 ms)
- Changing the language reset the other settings (channel, auto connect) to their defaults; only the language is updated now
- The CA-410 ran in LTD.AUTO instead of AUTO because the CA-310 speed constant was passed to it
- An infinite color temperature (CA-410 reports it for saturated colors) is shown as `T=n/a` in the log and in the button tooltip
- Saving the device JSON failed when a measurement contained an infinite value (CA-410 reports an infinite color temperature for saturated colors); non-finite values are now written as `null`
- A repeated zero calibration kept the device reported as calibrated for the whole new calibration; it is now reported as uncalibrated until the calibration finishes
- The measurement buttons and the Device info rows showed an empty tooltip box when there was nothing to tell (before the first measurement, for rows without remarks); a tooltip now appears only when it has text
- The interface shifted down by a few pixels after a device configuration was selected (the placeholder used a smaller font than the selected name)

---

## [1.3.0] - 2026-08-11

### Added
- Hierarchical device configuration menu: config files nested in subfolders now render as a cascading flyout menu instead of a flat dropdown, keeping configs for different orders visually separated
- Checkmark indicator for the currently selected configuration, shown at any nesting depth

---

## [1.2.4] - 2026-05-07

### Changed
- Application renamed from **WPF LCD Test** to **Screen Checker**
- Window title now displays version number dynamically (e.g. `Screen Checker 1.2.4`)
- Added release tooling: `tools/release/release_manager.py` for packaging and uploading builds to Nextcloud
- Updated README: project renamed, corrected build/test commands, added Releasing section

---

## [1.2.3] - 2026-02-03

### Changed
- Color validation tolerance increased from **0.1 to 0.15** (`COLOR_COORDINATES_TOLERANCE`)
- Refactored calibration flow to use unified `ExecuteConnectAsync` for consistent error handling across connect and calibrate operations

---

## [1.2.2] - 2026-01-28

### Added
- COM object lifecycle management tests in `ColorMeasurementServiceTests`
- Tests for `FileService` and `UploadService` covering error scenarios

### Fixed
- Critical memory leaks: `Process` disposal in file operations, event subscription cleanup, log output capped at 500 lines
- Race condition in calibration causing the calibration step to be skipped after initial device connection
- Forced device disconnect on calibration/connection errors for proper COM object cleanup
- XAML data binding regression introduced during ViewModel refactoring

---

## [1.2.1] - 2026-01-26

### Added
- XML documentation for all public methods and service interfaces

### Changed
- Fully migrated from Lazy singleton pattern to **Microsoft.Extensions.DependencyInjection** container with Singleton/Transient lifetimes
- Replaced custom file system wrappers with **System.IO.Abstractions** (`IFileSystem` / `MockFileSystem`) for consistent testability
- Centralized application-wide constants into `AppConstants` class (`ColorAnalyzer.MinChannel`, `ColorAnalyzer.MaxChannel`)
- Centralized path management via `IPathProvider` / `PathProvider` — eliminates hardcoded `AppDomain.CurrentDomain.BaseDirectory`
- Refactored `MeasurementViewModel` for clarity and modern C# idioms

---

## [1.2.0] - 2025-11-19

### Added
- Parallel report upload to Nextcloud server (`UploadService`) with `Task.Run` and folder scanning
- Upload result archiving: processed reports moved to archive folder after successful upload

### Changed
- Localization refactored: Chinese Simplified resources fully separated into `StringResources.zh-Hans.xaml`
- Removed remaining hardcoded UI strings; all user-visible text routed through `ILocalizationService`
- Runtime language switching stabilized with proper resource dictionary reload

---

## [1.1.0] - 2025-10-15

### Added
- Multi-channel measurement switch support (channels 0–99 via `AppConstants.ColorAnalyzer`)
- QA probe serial number detection (`QA_PROBE_SN` constant in `MeasurementViewModel`)
- Color coordinate validation for RGB primaries and 9 white point positions
- Measurement retry logic with `ConcurrentDictionary` for thread-safe per-location attempt tracking

### Changed
- Improved CA-310 connection reliability
- Reworked measurement status tracking moved to dedicated `MeasurementStatusService`

---

## [1.0.0] - 2025-04-28

### Added
- Initial release: WPF desktop application for LCD color testing
- Konica Minolta CA-200/CA-310 COM interop via `CA200SRVRLib`
- MVVM architecture with Material Design UI (English / Chinese Simplified)
- Measurement of brightness, contrast, color gamut, RGB primaries, white point, color temperature
- Device configuration via YAML files (`config/device_configs/`)
- Measurement results export to JSON and CSV
- Interface-based services with Moq-compatible wrappers for testability
- NUnit 3 test suite covering ViewModels, Services, and Models
