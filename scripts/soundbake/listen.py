"""Writes the listening page: every candidate cut as the game would get it, numbered in a shuffled order.

Which model and seed a number is shows only when "Show sources" is ticked. The page lists the picks and notes as
JSON to copy back into subjects.json or a message.
"""

import html
import random

SHUFFLE_SEED = 20261210

PAGE = """<!DOCTYPE html>
<html lang="en"><head><meta charset="utf-8"><title>DiscGalaxy sound candidates</title>
<style>
body {{ font: 15px system-ui, sans-serif; background: #111; color: #ddd; max-width: 60rem; margin: 2rem auto; }}
section {{ border-top: 1px solid #333; padding: .5rem 0 1rem; }}
.take {{ display: flex; gap: 1rem; align-items: center; margin: .3rem 0; }}
.take b {{ width: 2rem; text-align: right; }}
.source {{ color: #888; display: none; }}
body.sources .source {{ display: inline; }}
.prompt {{ color: #999; font-size: 13px; margin: .2rem 0; }}
input[type=text] {{ width: 30rem; background: #222; color: #ddd; border: 1px solid #444; }}
textarea {{ width: 100%; height: 14rem; background: #222; color: #ddd; }}
</style></head>
<body>
<h1>Sound candidates</h1>
<p>Each sound as the game would play it: trimmed, cut to length, leveled. Loops repeat. Pick one per sound; a note says what to change.</p>
<label><input type="checkbox" onchange="document.body.classList.toggle('sources', this.checked)"> Show sources</label>
{sections}
<h2>Picks</h2>
<button onclick="collect()">List picks</button>
<textarea id="out" readonly></textarea>
<script>
function collect() {{
  const picks = {{}};
  document.querySelectorAll('section').forEach(section => {{
    const id = section.dataset.sound;
    const chosen = section.querySelector('input[type=radio]:checked');
    const note = section.querySelector('input[type=text]').value.trim();
    if (chosen || note) picks[id] = {{ pick: chosen ? chosen.value : '', note: note }};
  }});
  document.getElementById('out').value = JSON.stringify(picks, null, 2);
}}
</script>
</body></html>
"""


def take_row(sound, number, candidate, loops):
    loop = " loop" if loops else ""
    return (
        f'<div class="take"><b>{number}</b>'
        f'<audio controls preload="none"{loop} src="{html.escape(sound.id)}/preview/{html.escape(candidate.name)}.ogg"></audio>'
        f'<label><input type="radio" name="{html.escape(sound.id)}" value="{html.escape(candidate.name)}"> pick</label>'
        f'<span class="source">{html.escape(candidate.name)}</span></div>'
    )


def section(sound, candidates, shuffler):
    order = list(candidates)
    shuffler.shuffle(order)
    rows = "".join(take_row(sound, number, candidate, sound.loop is not None) for number, candidate in enumerate(order, 1))
    prompts = "".join(
        f'<p class="prompt">p{number}: {html.escape(prompt)}</p>' for number, prompt in enumerate(sound.prompts, 1)
    )
    kind = "loop" if sound.loop else f"one-shot, at most {sound.keep:g} s"
    return (
        f'<section data-sound="{html.escape(sound.id)}"><h2>{html.escape(sound.id)} <small>({kind})</small></h2>'
        f"{prompts}{rows}"
        f'<input type="text" placeholder="note"></section>'
    )


def page(previewed):
    """`previewed` pairs each sound with the candidates that have a preview."""
    shuffler = random.Random(SHUFFLE_SEED)
    sections = "".join(section(sound, candidates, shuffler) for sound, candidates in previewed if candidates)
    return PAGE.format(sections=sections)
