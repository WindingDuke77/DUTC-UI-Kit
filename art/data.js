// The one file you edit for your Workshop art: your script's name, colour, texts and screens.
// Rules: everything after "const P =" must stay plain JSON (double quotes, no comments inside,
// no trailing commas), because render.ps1 reads it too. One entry per script; the key
// ("starter" here) is the same key as in pbkit.psd1, so the screen images match up.
//   accent  your accent colour as #rrggbb (the same one as COL_BRAND in the script)
//   name    the headline in two lines; the second line is drawn in the accent colour
//   icon    which screen (counting from 0) the icon shows
//   hero    screens on the banner: one number, or three for one big and two small
//   img     a preview image from art/screens/, made by render.ps1 as <key>_<screen>.png
//   hint    optional per screen: replaces "to any LCD or cockpit name" on its card
const BRAND = "DUTC";
const P = {
  "starter": {
    "title": "KIT STARTER",
    "accent": "#46c8d2",
    "name": ["KIT", "STARTER"],
    "desc": "A small battery list that shows how a script in the DUTC look is put together.",
    "feats": ["Total charge with a big gauge and four tiles", "One row per battery, long lists page by themselves", "Cockpit screens included"],
    "tags": ["[KIT]", "[KIT-LIST]"],
    "icon": 0,
    "hero": [0],
    "screens": [
      { "tag": "[KIT]", "title": "Total charge", "img": "screens/starter_gauge.png",
        "blurb": "How full the batteries are, whether they are charging or draining, and the power going in and out." },
      { "tag": "[KIT-LIST]", "title": "Battery list", "img": "screens/starter_paged.png",
        "blurb": "Every battery with its own charge bar. The dot shows charging, draining or idle." }
    ]
  }
};
