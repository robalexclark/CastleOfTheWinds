"""Check captured fresh and imported Episode Two routes through HTTP."""
import gzip
import hashlib
import json
import os
from pathlib import Path
import urllib.error
import urllib.request

BASE = os.environ.get("CASTLE_HTTP_BASE", "http://127.0.0.1:5080")


def json_request(path, body=None, expected=200):
    data = None if body is None else json.dumps(body).encode()
    headers = {} if data is None else {"Content-Type": "application/json"}
    request = urllib.request.Request(BASE + path, data=data, headers=headers)
    try:
        with urllib.request.urlopen(request, timeout=30) as response:
            status, payload = response.status, response.read()
    except urllib.error.HTTPError as error:
        status, payload = error.code, error.read()
    assert status == expected, (path, status, payload)
    return json.loads(payload) if payload else None


def binary_json_request(path, body, expected=200):
    request = urllib.request.Request(BASE + path, data=body,
                                     headers={"Content-Type": "application/octet-stream"})
    try:
        with urllib.request.urlopen(request, timeout=30) as response:
            status, payload = response.status, response.read()
    except urllib.error.HTTPError as error:
        status, payload = error.code, error.read()
    assert status == expected, (path, status, payload)
    return json.loads(payload) if payload else None


def walk(game_id, actions):
    state = None
    messages = []
    for action in actions:
        result = json_request(f"/api/2/games/{game_id}/move", {"action": action})
        assert result["moved"], (action, result)
        state = result["state"]
        if result["message"]:
            messages.append(result["message"])
    return state, messages


def enter_level_two(game_id):
    state, _ = walk(game_id, [1] * 7 + [8, 7, 7] + [8] * 5 + [1] * 9)
    assert (state["level"], state["x"], state["y"]) == (0, 20, 1)
    state = json_request(f"/api/2/games/{game_id}/move", {"action": 1})["state"]
    assert (state["level"], state["x"], state["y"]) == (1, 51, 39)
    state, _ = walk(game_id, [8] * 15 + [7] + [8] * 23)
    assert (state["level"], state["x"], state["y"]) == (1, 12, 1)
    state = json_request(f"/api/2/games/{game_id}/move", {"action": 1})["state"]
    assert (state["level"], state["x"], state["y"]) == (2, 12, 24)
    return state


for page in ("/episode-two.html", "/episode-two.js"):
    with urllib.request.urlopen(BASE + page, timeout=30) as response:
        assert response.status == 200 and response.read()

created = json_request("/api/2/games", {"attributes": [40, 40, 40, 40]})
game_id = created["id"]
state = created["state"]
assert state["level"] == 0 and (state["x"], state["y"]) == (28, 23)

scene = json_request(f"/api/2/games/{game_id}/scene")
assert (scene["scene"]["width"], scene["scene"]["height"]) == (48, 48)
assert scene["operations"] and scene["assets"]
for asset in scene["assets"]:
    with urllib.request.urlopen(f'{BASE}/api/2/resource/{asset["resourceIndex"]}', timeout=30) as response:
        assert response.status == 200 and response.read()

moved = json_request(f"/api/2/games/{game_id}/move", {"action": 8})
first = moved["state"]["story"]
assert first and first["hasNext"] and first["text"]
second_state = json_request(f"/api/2/games/{game_id}/story/advance", {})
second = second_state["story"]
assert second and not second["hasNext"] and second["text"] != first["text"]
closed_state = json_request(f"/api/2/games/{game_id}/story/advance", {})
assert closed_state["story"] is None
assert json_request(f"/api/2/games/{game_id}")["state"] == closed_state

route_game = json_request("/api/2/games", {"attributes": [45, 45, 45, 45]})
route_id = route_game["id"]
state = enter_level_two(route_id)
state, _ = walk(route_id, [1] * 9 + [7] * 7 + [3] * 13 + [7] * 6 + [1] * 10)
assert (state["level"], state["x"], state["y"]) == (2, 12, 5)
scene = json_request(f"/api/2/games/{route_id}/scene")
assert (scene["scene"]["width"], scene["scene"]["height"]) == (25, 25)
before_wall = json_request(f"/api/2/games/{route_id}")["state"]
blocked = json_request(f"/api/2/games/{route_id}/move", {"action": 1})
assert not blocked["moved"] and blocked["state"] == before_wall

fight_game = json_request("/api/2/games", {"attributes": [45, 45, 45, 45]})
fight_id = fight_game["id"]
enter_level_two(fight_id)
state, messages = walk(fight_id, [1] * 9 + [3] * 11 + [1] * 6 + [7] * 4 + [5] * 3 + [3] * 3 + [1] * 3)
actual = (state["level"], state["x"], state["y"], state["health"])
assert actual == (2, 22, 9, 5), (actual, messages)
assert "The Carrion Creeper attacks you 6 times and hits you 5 times!" in messages

north_game = json_request("/api/2/games", {"attributes": [45, 45, 45, 45]})
north_id = north_game["id"]
enter_level_two(north_id)
state, _ = walk(north_id, [1] * 9 + [3] * 11 + [1] * 6 + [7] * 4 + [5] * 3 + [3] * 3 + [1] * 3)
assert (state["level"], state["x"], state["y"], state["health"]) == (2, 22, 9, 5)
state, _ = walk(north_id, [7] * 3 + [5] * 3 + [3] * 4)
assert (state["x"], state["y"]) == (23, 12)
assert not json_request(f"/api/2/games/{north_id}/move", {"action": 3})["moved"]
state, _ = walk(north_id, [5] * 3)
assert (state["x"], state["y"]) == (23, 15)
assert not json_request(f"/api/2/games/{north_id}/move", {"action": 5})["moved"]
state, west_messages = walk(north_id, [7] * 20)
assert (state["x"], state["y"], state["clock"], state["health"]) == (3, 15, 0xdad, 6)
assert west_messages == []
state, north_messages = walk(north_id, [1, 3, 4])
assert (state["level"], state["x"], state["y"], state["clock"], state["health"]) == (2, 5, 15, 0xdf8, 6)
assert north_messages == []
north_scene = json_request(f"/api/2/games/{north_id}/scene")
assert (north_scene["scene"]["width"], north_scene["scene"]["height"]) == (25, 25)
state, creeper_messages = walk(north_id, [3] * 4)
assert (state["level"], state["x"], state["y"], state["clock"], state["health"], state["deathReason"]) == (
    2, 9, 15, 0xe5c, -1, "Killed by a Carrion Creeper")
assert creeper_messages == ["The Carrion Creeper attacks you 6 times and hits you 5 times!"]
before_creeper_death_move = json_request(f"/api/2/games/{north_id}")["state"]
dead_creeper_move = json_request(f"/api/2/games/{north_id}/move", {"action": 7}, expected=409)
assert dead_creeper_move["message"] == "A dead Episode Two character cannot move."
assert json_request(f"/api/2/games/{north_id}")["state"] == before_creeper_death_move

before_north_wall = json_request(f"/api/2/games/{fight_id}")["state"]
north_wall = json_request(f"/api/2/games/{fight_id}/move", {"action": 1})
assert not north_wall["moved"] and north_wall["message"] is None and north_wall["state"] == before_north_wall
state, west_messages = walk(fight_id, [7])
assert (state["level"], state["x"], state["y"], state["health"]) == (2, 21, 9, 5)
assert west_messages == []
state, followup_messages = walk(fight_id, [7, 7, 5, 5, 5, 3, 3, 3])
assert (state["level"], state["x"], state["y"], state["health"]) == (2, 22, 12, 5)
assert followup_messages == []
state, edge_messages = walk(fight_id, [3])
assert (state["level"], state["x"], state["y"], state["health"]) == (2, 23, 12, 5)
assert edge_messages == []
before_east_wall = json_request(f"/api/2/games/{fight_id}")["state"]
east_wall = json_request(f"/api/2/games/{fight_id}/move", {"action": 3})
assert not east_wall["moved"] and east_wall["message"] is None and east_wall["state"] == before_east_wall
state = east_wall["state"]
state, south_exit_messages = walk(fight_id, [5, 5, 5])
assert (state["level"], state["x"], state["y"], state["health"]) == (2, 23, 15, 5)
assert south_exit_messages == []
before_south_wall = json_request(f"/api/2/games/{fight_id}")["state"]
south_wall = json_request(f"/api/2/games/{fight_id}/move", {"action": 5})
assert not south_wall["moved"] and south_wall["message"] is None and south_wall["state"] == before_south_wall
state = south_wall["state"]
state, west_hallway_messages = walk(fight_id, [7] * 20)
assert (state["level"], state["x"], state["y"], state["health"]) == (2, 3, 15, 6)
assert west_hallway_messages == []
scene = json_request(f"/api/2/games/{fight_id}/scene")
assert (scene["scene"]["width"], scene["scene"]["height"]) == (25, 25)
# The captured final frame draws awakened species19 at (2,14) with icon 318.
assert any(draw["kind"] == 2 and draw["resourceId"] == 318 for draw in scene["operations"])
state, west_messages = walk(fight_id, [7])
assert (state["level"], state["x"], state["y"], state["health"], state["clock"]) == (2, 2, 15, 6, 0xdc6)
assert west_messages == []
bump = json_request(f"/api/2/games/{fight_id}/move", {"action": 1})
state = bump["state"]
assert not bump["moved"] and bump["message"] == "You hit the Huge Ogre!\nThe Huge Ogre hits you!"
assert (state["level"], state["x"], state["y"], state["health"], state["clock"], state["deathReason"]) == (
    2, 2, 15, 0, 0xdf8, "Killed by a Huge Ogre")
assert json_request(f"/api/2/games/{fight_id}")["state"] == state
death_scene = json_request(f"/api/2/games/{fight_id}/scene")
assert (death_scene["scene"]["width"], death_scene["scene"]["height"]) == (25, 25)
refused = json_request(f"/api/2/games/{fight_id}/move", {"action": 7}, expected=409)
assert refused["message"] == "A dead Episode Two character cannot move."
assert json_request(f"/api/2/games/{fight_id}")["state"] == state

project = Path(__file__).resolve().parents[1]
evidence = project / "evidence/ghidra"
with gzip.open(evidence / "episode-2-part-one-native-page15-import-oracle.json.gz", "rt") as source:
    imported_fixture = json.load(source)
winner_save = (evidence / "application-save-page15-winner-episode-1.bin").read_bytes()
assert hashlib.sha256(winner_save).hexdigest() == imported_fixture["nativePage15InputSha256"]
nonwinner_save = (evidence / "application-save-stream-episode-1.bin").read_bytes()
rejected = binary_json_request("/api/2/games/import", nonwinner_save, expected=409)
assert rejected["message"] == "Only winning characters from game one can be brought forward."

imported = binary_json_request("/api/2/games/import", winner_save)
import_id, state = imported["id"], imported["state"]
assert (state["level"], state["x"], state["y"], state["story"]["page"]) == (0, 28, 23, 1)
state = json_request(f"/api/2/games/{import_id}/story/advance", {})
assert state["story"] is None
state = json_request(f"/api/2/games/{import_id}/move", {"action": 1})["state"]
assert (state["level"], state["x"], state["y"]) == (0, 28, 22)

mode_one = imported_fixture["mode1Connector"]
for action in mode_one["approachActions"]:
    moved = json_request(f"/api/2/games/{import_id}/move", {"action": action})
    assert moved["moved"]
state = json_request(f"/api/2/games/{import_id}/move", {"action": 1})["state"]
assert (state["level"], state["x"], state["y"]) == (1, 51, 39)

mode_one_level_two = imported_fixture["mode1LevelTwoConnector"]
for action in mode_one_level_two["routeActions"]:
    moved = json_request(f"/api/2/games/{import_id}/move", {"action": action})
    assert moved["moved"]
state = json_request(f"/api/2/games/{import_id}/move", {"action": 1})["state"]
assert (state["level"], state["x"], state["y"]) == (2, 12, 24)

for route_name in ("movementAfterEntry", "encounterAfterCorridor"):
    route = mode_one_level_two[route_name]
    for expected in route["steps"]:
        moved = json_request(f"/api/2/games/{import_id}/move", {"action": expected["action"]})
        expected_moved = expected.get("playerMoved", expected["nativeReturn"] == 1)
        assert moved["moved"] == expected_moved, (route_name, expected["action"], moved)
        state = moved["state"]
        focus = bytes.fromhex(expected["state"]["focusAndHistory"])
        health = int.from_bytes(bytes.fromhex(expected["calendarEffects"]["healthAndMana"])[:2], "little", signed=True)
        native_clock = int.from_bytes(bytes.fromhex(expected["state"]["clock"]), "little")
        assert (state["x"], state["y"], state["health"], state["clock"]) == (
            focus[1], focus[0], health, native_clock), (route_name, expected["action"], state)
final_step = mode_one_level_two["encounterAfterCorridor"]["steps"][-1]
focus = bytes.fromhex(final_step["state"]["focusAndHistory"])
native_death = bytes.fromhex(final_step["state"]["deathReason"]).split(b"\0", 1)[0].decode("latin1")
actual = (state["level"], state["x"], state["y"], state["health"], state["clock"], state["deathReason"])
assert actual == (2, focus[1], focus[0], -1,
                  int.from_bytes(bytes.fromhex(final_step["state"]["clock"]), "little"), native_death), actual
assert native_death == "Killed by a Carrion Creeper"
scene = json_request(f"/api/2/games/{import_id}/scene", expected=409)
assert scene["message"] == (
    "Episode Two level-two scene rendering is recovered only for captured corridor, hallway, east-room-to-west-hallway, "
    "north-and-east west-room, and lethal Huge Ogre route states.")
dead = json_request(f"/api/2/games/{import_id}/move", {"action": 7}, expected=409)
assert dead["message"] == "A dead Episode Two character cannot move."
assert json_request(f"/api/2/games/{import_id}")["state"] == state

print("PASS Episode Two HTTP: fresh mode0 route, native page15 import, mode1 connectors, 46 corridor steps and 59-action route match the captured Creeper death; non-winning save and post-death movement refuse explicitly.")
