# The checks

Every rule here comes from a real edit round, client complaint or partner comment on our
own deliveries. The "Seen" lines are those cases, so you know what to look for.

## 1. Task match

- **Every design × every size.** Make a table: design (rows) × size (columns), tick what exists.
  A missing cell is MUST FIX. If the task says "all formats" without a list, the Meta default
  is 1080x1080, 1080x1350 and 1080x1920, plus 1200x628 when there is a link ad or wide banner.
  Seen: three product images delivered without 1080x1350; a designer reported "all formats
  already done" while two sizes were missing.
- **Folder is clean.** Only the final files. No older version next to the new one, no file from
  another task, no product that was replaced. Old versions go in a subfolder called `Old`.
  Seen: an old image still saying "UDSALG" left in the folder next to the new "JANUARUDSALG";
  a product image disappeared from the folder in the second round; one subfolder was not
  updated at all while the others were.
- **Every comment applied.** List each fix asked for in the task comments and check each one
  on each size. A fix applied on 1080x1080 but not on 1080x1350 is still open.
- **Text is exactly the task text.** Compare character by character: letters, æ ø å ä ö,
  capitals, spaces, punctuation, line breaks, numbers. Any word on the image that is not in the
  task: MUST FIX, unless the task allows free text.
  Seen: a town name missing its last letter; a double space inside a shop name; missing
  spaces between words; "Spar Op til" instead of "Spar op til"; "FØRPRIS" instead of "FØR";
  "SPAR OP TIL" where the task said "SPAR 4.000,-"; a missing "NU" before the price; "20%"
  instead of "20 %"; "www." added to a URL; an "F" left in a word; "gea" instead of "gear".
- **Names are exact.** Product, model and brand names exactly as on the shop page or supplier
  material. Seen: "ULTRRA GRIP" for ULTRAGRIP, "WINRAC PRO+" for WINTRAC PRO+, another
  brand's tyre name on an image, the wrong bike model on one image of a set, a product name from an
  old list that the task said not to use.
- **Numbers and maths.** FØR − NU = SPAR. Percentages match the offer. Dates are real dates
  and the weekday is right for that year (calculate it). Opening hours match the task line by
  line. Seen: a saving of 4.000 shown where it should be 40.000; open and closed days swapped
  on an opening-hours image.
- **One offer per image.** Different offer types (percent off, new price, bundle, free gift)
  never share one image. Seen: "20 %" next to a bike that had a new price, not 20 % off.
- **The offer is true for what is shown.** A product on the image must be part of the offer
  and must exist in the shop. Seen: a "Spar op til 4.000,-" line on a picture of accessories
  that had no such saving; a jacket shown that the webshop does not sell.
- **Required lines.** Conditions like "Så længe lager haves", "Frem til jul", "Kun i butikken"
  are on every size if the task asks for them.

## 2. Language

See [nordic-style.md](nordic-style.md) for the rules per market. MUST FIX when broken.
Also: the right language for the market (no Danish text on a Swedish ad), the right country
symbols (no Danish flag on Swedish or Finnish material), and the right currency.

## 3. Phone test and safe zones

- **Look at every `__phone.png`.** That is the real size in a phone feed. If you have to
  squint at a line, it is too small. Rule of thumb on a 1080 px wide image: headline at least
  font size 90 px, prices at least 70 px, the smallest line (conditions, dates) at least 36 px.
  Measure capital letters: they are about 70 % of the font size, so a 36 px line has capitals
  about 25 px tall. Thin or script fonts need more. Seen: "Frem til jul, så længe lager haves" too small on every size;
  text in a price box too small to read in a Meta ad; "30 % på alle sko og tøj" too small.
- **Contrast.** Text must stand out from what is behind it. Light text on a light photo,
  red on red or thin white on a busy picture fails. No text over the busy part of a photo.
- **9:16 (Stories/Reels) safe zones.** Look at every `__safezone.png`. No text, logo, price or
  product in the top 14 % (profile name) or the bottom 35 % (caption, buttons on Reels), and
  keep 6 % free on the left and right. MUST FIX. Seen: logo behind the profile picture; a
  condition line covered by the Stories button; products sitting in the bottom zone.
- **Other placements.** Keep important things at least 5 % from every edge on all sizes.
  Website banners: ask for the safe area if the task does not say it (seen: a price circle
  outside the middle 610 px of a website top banner, which is cut off on phones).
- **Nothing crosses text.** Decorations (strings, ribbons, snowflakes, product edges) never
  run through or touch letters or prices. Seen: an ornament string running through the price.

## 4. Product and message

- **One second rule.** At phone size, can a stranger say what it is and what the offer is in
  one second? If not, the hierarchy is wrong: one headline, one offer, one small line, logo.
- **Product is the hero.** In a product or offer ad the products fill at least one third of the
  image, are sharp, large and complete. Seen: products at 8 % of the image, black products on
  a dark red background, which a partner called impossible to see.
- **Contrast for the product.** Dark products go on a light or mid background, light products
  on a darker one. Add a soft, realistic shadow under cut-out products so they stand on
  something and do not float.
- **Whole product.** Do not cut off parts of the product the buyer cares about. Crops for
  9:16 are your call, but say if the product is no longer recognisable.
- **The real product.** The product photo is the actual model and colour that is on offer,
  from the shop or the supplier. Check the source file name and the shop page if unsure.
  Seen: a product photo whose source file had another model's name.

## 5. Season, weather and place

Judge against the **live dates** and the **market**. See the season table in
[nordic-style.md](nordic-style.md).
- Clothes, light, landscape, plants and activities match the weather in that country at that
  time. Seen: a man in shorts and t-shirt on a bike in a December ad (the partners noticed it
  in their own feed before we did); a summer photo with roses in winter.
- Landscape fits the country. Denmark is flat: no mountains, no alpine roads. Seen: a winter
  campaign background with mountains that had to be redone as "a Danish snow road".
- Snow only when the live period is likely to have it, and never as the only option for an
  ad that runs into spring. When snow melts, snowy ads must come down (seen: a winter tyre ad
  with a foot braking in snow pulled in late February).
- No holiday words or symbols outside their period (no Christmas after 24 December unless it is
  about Christmas opening hours, no "Black Friday" in December, no summer holiday in autumn).
- When the season changes, look at **all running visuals** of the client, not only the new one,
  and tell the specialist which live ones are now out of season.

## 6. Brand

- **Right brand.** The client's own logo and colours. A dealer in a chain uses the logo and
  rules for that dealer, not the chain's general logo, and a client that is not part of a chain
  never gets the chain's branding. Seen: a dealer ad delivered with the chain's slogan instead of
  the dealer's own logo; a non-member delivered in the chain's design.
- **Logo untouched.** Original file, not redrawn, not stretched, no drop shadow, glow,
  outline or added effect, correct colour version for the background, enough free space around
  it, placement as the brand guide says. Supplier and partner logos follow their own guide
  strictly. Seen: a supplier rejected an ad because of a drop shadow on their logo.
- **Colours and fonts** from the brand guide. Sample colours from the logo file, not by eye.
  If the guide has no fonts, match the client's website.
- **Same family.** Compare with the client's previous approved designs and the reference in
  the task before inventing something new. All sizes of one design look like the same design
  (contact sheet), not like four different ads.

## 7. Craft and "looks AI-made"

A failed banner can look machine-made and pasted together at a glance. These are the signs. Any one of them on the product or text is MUST FIX; on the background SHOULD FIX.
- **Pasted look**: hard or haloed cut-out edges, product without a shadow, light coming from a
  different side on product and background, product colours that do not match the scene.
- **Perspective**: product and ground do not agree (seen: tyres on a road with a different
  angle than the tyres).
- **Invented or changed details**: AI changed letters on a product (seen: tyre sidewall
  lettering altered, rejected by the supplier), extra or missing parts, a chain or cable
  crossing the bike, melted hands, wrong number of fingers, unreadable fake text on signs.
- **Upscaled blur**: soft or smeared areas, JPEG blocks, sharp text over a blurry product.
- **Too much**: glow, outer stroke, heavy drop shadows, bevels, gradients on text, many
  stickers and bursts, many fonts. Two fonts maximum, one effect maximum.
- **Alignment and spacing**: lines centred or aligned on the same axis, even spacing,
  consistent capitals across lines.

## 8. Style

See [nordic-style.md](nordic-style.md). If the design breaks the Scandinavian/European taste
in a way a partner would notice, SHOULD FIX. If it is only a taste question, YOUR CALL.

## 9. Law and trust

- **Health clients** (clinics, chiropractors, physiotherapists, dentists, opticians, therapists):
  no patient testimonials or quotes, no before/after, no photo that shows or suggests a patient's
  condition, no "offer now" pressure (flash sale, countdown). MUST FIX. Some health clients have
  stricter own rules (for example no video): check their Usage rules.
- **AI-generated realistic people or scenes**: tell the specialist in the delivery note that
  the image is AI-generated, so it can be labelled where required (EU rules on AI content and
  Meta's "AI info"). Product photos from the shop on an AI background count too.
- **Real people**: only people the client has approved. Some clients have asked us never to use
  certain people (for example someone who left the company); check project notes. When the task
  says "no faces", no faces.
- **Client's own photos first.** If the task or Drive has the client's own photos (their
  workshop, staff, shop), use them before stock or AI. Real people from the client's own place
  sell better, and the partners notice stock photos when good own photos exist.
- **Only approved images.** If a folder marks images as OK or not OK, use only the OK ones.

## 10. Print (only print files)

- **Size** exactly as ordered (A5, A4, 60x80 cm, mesh banner size).
- **Resolution**: 300 dpi at the final printed size for flyers and posters (`--print`). Very
  large banners and pylons can be lower, but ask the printer. AI images and web images are
  usually far too small for print. Seen: a printer refused flyers and posters as "very low
  resolution" twice, including after the export was changed; images were not embedded.
- **Bleed** 3 mm unless the printer says otherwise, crop marks if they ask, nothing important
  within 5 mm of the trim.
- **Colour** CMYK if the printer asks for it. Check that colours do not shift badly.
- **Fonts** embedded or outlined. **Images** embedded, not linked.
- **Distance reading**: signs, pylons and banners seen from a car need very bold, large,
  capital headlines and very few words. "It must be readable at 80 km/h."
