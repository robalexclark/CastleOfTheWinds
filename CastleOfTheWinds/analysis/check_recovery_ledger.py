"""Validate recovery metadata and its generated summary; never execute native captures."""
import json
import hashlib
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
REQUIRED = {'id', 'nativeSegment', 'nativeAddress', 'routine', 'entryPoints', 'callers',
            'status', 'dependencies', 'evidenceReferences', 'owningTests',
            'missingOperations', 'owner', 'lastVerifiedCommit', 'knownDivergences'}
STATUSES = ('general', 'captured-only', 'stub', 'not-started')


def require(condition, message):
    if not condition:
        raise ValueError(message)


def validate_source_bindings(bindings):
    require(isinstance(bindings, dict) and bindings, 'Review needs a nonempty source binding')
    for name, expected in bindings.items():
        path = (ROOT / name).resolve()
        require(name.startswith(('Game/', 'Runtime/', 'Recovery/')) and
                any(path.is_relative_to(ROOT / folder) for folder in ('Game', 'Runtime', 'Recovery')) and 'SelfTest' not in path.name and path.suffix == '.cs' and
                path.is_file() and hashlib.sha256(path.read_bytes()).hexdigest() == expected,
                'Stale production source review: ' + name)


def validate_room_inventory(entry, native):
    required={'Runtime/SpecialRoomBuilder.cs','Runtime/DungeonTerrainBuilder.cs','Runtime/FixedDungeonRoomBuilder.cs',
              'Game/SpecialRoomRules.cs','Recovery/SpecialRoomRecovery.cs'}
    bindings=entry.get('sourceBindings',{})
    require(isinstance(bindings,dict) and set(bindings)==required,'Room audit needs every reviewed production source')
    validate_source_bindings(bindings)
    recorded=entry.get('roomTableInventory',{})
    require(recorded.get('shapes')==native['shapes'] and recorded.get('fixedTables')==native['fixedTables'],
            'Room shapes or native fixed callers changed')
    cases=recorded.get('definitions',[])
    require(len(cases)==len(native['definitions']),'Room audit must account for all23 definitions')
    for case,original in zip(cases,native['definitions']):
        require(all(case.get(key)==value for key,value in original.items()) and
                type(case.get('definition')) is int and type(case.get('shape')) is int, 'Room definition/index/shape changed')
        require(case.get('status') in STATUSES and isinstance(case.get('missingOperations'),list),
                'Room definition needs a fixed status and operations')
        if case['status']=='general':
            require(not case['missingOperations'] and case.get('owningTests') and
                    all(test in entry['owningTests'] for test in case['owningTests']) and
                    case.get('lastVerifiedCommit')==entry['lastVerifiedCommit'], 'General room needs owning proof')
        else:
            require(case['missingOperations'] and all(isinstance(op,str) and
                    ('1050:1f42' in op or '1050:206c' in op) and 'needs more captures' not in op.lower() and
                    'different fingerprint' not in op.lower() for op in case['missingOperations']),
                    'Partial room needs its missing native placement/application operation')
    if entry['status']=='general':
        require(all(case['status']=='general' for case in cases),'General room integration cannot contain partial definitions')


def validate_fountain_inventory(entry, native):
    bindings=entry.get('sourceBindings',{})
    require(set(bindings)=={'Game/FountainDrinkRules.cs','Runtime/LevelWorld.cs','Runtime/OpeningGameSession.cs'},
            'Fountain review needs its rule and both production callers')
    validate_source_bindings(bindings)
    cases=entry.get('tableCases',[])
    require(len(cases)==50,'Fountain inventory must account for all50 native slots')
    for case,original in zip(cases,native):
        require(all(case.get(key)==value for key,value in original.items()),'Fountain native descriptor changed')
        require(case.get('status') in STATUSES and case.get('implementation') and
                isinstance(case.get('missingOperations'),list),'Fountain case needs status and implementation')
        if case['status']=='general':
            require(not case['missingOperations'] and case.get('owningTests') and
                    all(test in entry['owningTests'] for test in case['owningTests']) and
                    case.get('lastVerifiedCommit')==entry['lastVerifiedCommit'],'General fountain needs owning proof')
        else:
            require(case['missingOperations'] and all('1088:2134' in op or '1080:070a' in op
                    for op in case['missingOperations']),'Partial fountain must name its native dispatch operation')
    if entry['status']=='general':
        require(all(case['status']=='general' for case in cases),'General fountain cannot contain partial slots')


def validate_factory_dispatch(entry, native_cases):
    bindings = entry.get('sourceBindings', {})
    require(isinstance(bindings, dict) and 'Runtime/GeneratedItemFactory.cs' in bindings,
            'Factory audit needs a source-bound production scope')
    validate_source_bindings(bindings)
    cases = entry.get('dispatchCases', [])
    require(len(native_cases) == 20 and len(cases) == 20 and
            [case.get('kind') for case in cases] == list(range(1, 21)) and
            all(type(case['kind']) is int for case in cases),
            'Item factory needs every native kind1..20 exactly once')
    for case, native in zip(cases, native_cases):
        require(all(case.get(key) == value for key, value in native.items()),
                'Item factory native target/callee changed')
        require(case.get('status') in STATUSES and isinstance(case.get('implementation'), str) and
                case['implementation'].strip() and isinstance(case.get('missingOperations'), list),
                'Invalid item factory case status')
        if case['status'] == 'general':
            require(not case['missingOperations'] and case.get('lastVerifiedCommit') == entry.get('lastVerifiedCommit') and
                    case.get('lastVerifiedCommit') and isinstance(case.get('owningTests'), list) and
                    case['owningTests'] and all(test in entry['owningTests'] for test in case['owningTests']),
                    'General factory case needs committed owning evidence')
        else:
            require(case['missingOperations'] and all(isinstance(op, str) and op.strip() and
                    'needs more captures' not in op.lower() and 'different fingerprint' not in op.lower()
                    for op in case['missingOperations']),
                    'Partial factory case needs a named native operation')
            require(any(case['nativeEntry'] in op or '1068:07c2' in op for op in case['missingOperations']),
                    'Partial factory case must name its native routine or dispatcher')
    if entry['status'] == 'general':
        require(all(case['status'] == 'general' for case in cases),
                'General factory dispatcher cannot contain partial native cases')


def validate_reservation(reservation):
    require(reservation.get('schemaVersion') == 1 and reservation.get('episode') == 1 and
            reservation.get('status') in ('reserved-not-generated', 'validated-prepared-start'),
            'Invalid held-out reservation')
    seeds = reservation.get('seeds', [])
    require(len(seeds) == 32 and all(type(seed) is int and 0 <= seed <= 0xffffffff for seed in seeds) and
            seeds == sorted(set(seeds)), 'Held-out reservation needs 32 distinct unsigned seeds')
    require(reservation.get('floors') == [3, 4, 5] and reservation.get('difficulties') == [0, 1, 2, 3] and
            reservation.get('turnsPerTrajectory') == 32, 'Held-out matrix changed')
    builds = reservation.get('builds', [])
    require(len(builds) == 3 and len({build['name'] for build in builds}) == 3 and
            all(len(build['attributes']) == 4 and all(type(v) is int and 20 <= v <= 72 for v in build['attributes'])
                and sum(build['attributes']) == 230 for build in builds), 'Invalid held-out character builds')
    require(reservation.get('reservedAfterCommit') and reservation.get('policy') and reservation.get('limitations'),
            'Held-out reservation lacks provenance or limitations')
    if reservation['status'] == 'validated-prepared-start':
        result = reservation.get('validation', {})
        require(result.get('status') == 'all-gameplay-comparisons-match' and
                result.get('seedsPassed') == len(seeds) and result.get('actionsCompared', 0) > 0 and
                result.get('floorDifficultyBuildStrata', 0) >= 12 and result.get('randomDraws', 0) > 0 and
                result.get('startingState') == 'prepared-second-area-journey' and
                result.get('validatedByCommit') and result.get('limitations'),
                'Held-out validation result is incomplete')


def validate_clean_start_turns_reservation(reservation):
    cases = reservation.get('cases', [])
    builds = reservation.get('builds', [])
    require(reservation.get('schemaVersion') == 1 and reservation.get('episode') == 1 and
            reservation.get('operation') == 'clean-start-turns' and
            reservation.get('status') in ('reserved-not-run', 'validated') and
            reservation.get('startingState') == 'prepared-native-constructor-state' and
            reservation.get('reservedAfterCommit') and len(cases) == 12 and len(builds) == 3,
            'Invalid clean-start turn reservation')
    require([build.get('name') for build in builds] == ['clean-physical-a', 'clean-physical-b', 'clean-balanced-c'] and
            all(len(build.get('attributes', [])) == 4 and all(type(value) is int and 20 <= value <= 72 for value in build['attributes'])
                and sum(build['attributes']) == 230 for build in builds),
            'Invalid clean-start character builds')
    seeds = [case.get('seed') for case in cases]
    require(all(type(seed) is int and 0 <= seed <= 0xffffffff for seed in seeds) and len(set(seeds)) == 12 and
            all(case.get('status') in ('reserved-not-run', 'validated') and case.get('reservedAfterCommit') for case in cases),
            'Clean-start reservation requires twelve distinct, sourced unsigned seeds')
    require({(case.get('floor'), case.get('difficulty')) for case in cases} ==
            {(floor, difficulty) for floor in (3, 4, 5) for difficulty in range(4)} and
            all(case.get('build') == builds[case['floor'] - 3]['name'] for case in cases),
            'Clean-start reservation must cover every floor/difficulty stratum with its assigned build')
    retired = reservation.get('retiredCases', [])
    retired_seeds = [case.get('seed') for case in retired]
    require(all(type(seed) is int and 0 <= seed <= 0xffffffff for seed in retired_seeds) and
            len(set(retired_seeds)) == len(retired_seeds) and set(seeds).isdisjoint(retired_seeds) and
            all(case.get('outcome') in ('retired-managed-death-before-target', 'retired-gameplay-message-mismatch',
                                        'retired-step-driver-message-mismatch', 'retired-route-finder-failure') and
                case.get('retiredAfterCommit') and case.get('build') in {build['name'] for build in builds}
                for case in retired), 'Invalid or reused retired clean-start case')
    require(reservation.get('comparison') == ['player', 'map', 'actors', 'inventory', 'effects', 'clock',
            'messages', 'randomDraws', 'logicalRecords'] and reservation.get('policy') and reservation.get('limitations'),
            'Clean-start reservation lacks comparison contract or limitations')
    if reservation['status'] == 'validated':
        result = reservation.get('validation', {})
        require(result.get('validatedByCommit') and result.get('casesPassed') == len(cases) and
                result.get('actionsCompared', 0) >= len(cases) and result.get('randomDraws') is not None and
                len(result.get('cases', [])) == len(cases) and
                all(item.get('diagnostic') == 'DungeonTerrainSelfTest.Run pre-population stair BFS' and
                    isinstance(item.get('stairConnectivity', {}).get('anyReachable'), bool) and
                    item.get('classification') in ('reachable-map-compared', 'expected-unreachable-map-compared',
                                                    'valid-death-compared') and
                    item.get('outcome') == 'prepared-native-state-parity'
                    for item in result['cases']),
                'Clean-start validation result is incomplete')
    attempts = reservation.get('validationAttempts', [])
    retired_ids = {case['id'] for case in retired}
    attempted_retirements = set()
    for attempt in attempts:
        ids = set(attempt.get('retiredCaseIds', []))
        require(attempt.get('validatedByCommit') and attempt.get('actionsCompared', 0) > 0 and
                attempt.get('orderedRngDraws') is not None and attempt.get('evidence') and attempt.get('limitation'),
                'Clean-start validation attempt lacks provenance')
        if attempt.get('outcome') == 'partial-with-retirements':
            require(attempt.get('casesMatched') + attempt.get('casesRetired') == 12 and
                    len(ids) == attempt.get('casesRetired') and ids <= retired_ids and
                    attempted_retirements.isdisjoint(ids),
                    'Partial clean-start validation attempt lacks its retirement accounting')
            attempted_retirements.update(ids)
        elif attempt.get('outcome') == 'partial-with-failures':
            cases = attempt.get('cases', [])
            failed = {case.get('id') for case in cases if case.get('outcome') != 'prepared-native-state-parity'}
            classifications = attempt.get('casesClassified', {})
            require(len(cases) == len(reservation['cases']) and
                    {case.get('id') for case in cases} == {case['id'] for case in reservation['cases']} and
                    attempt.get('casesMatched', 0) + attempt.get('casesFailed', 0) == len(cases) and
                    failed == set(attempt.get('failedCaseIds', [])) and failed and
                    sum(classifications.values()) == len(cases) and attempt.get('limitation'),
                    'Failed clean-start reservation cases lack explicit, non-retiring classifications')
            require(all(case.get('classification') in ('reachable-map-compared', 'expected-unreachable-map-compared',
                                                       'valid-death-compared', 'gameplay-mismatch', 'harness-error')
                        for case in cases), 'Clean-start failure has an unknown classification')
        else:
            classifications = attempt.get('casesClassified', {})
            require(attempt.get('outcome') == 'passed-prepared-native-state-comparison' and
                    attempt.get('casesMatched') == 12 and not ids and sum(classifications.values()) == 12,
                    'Completed clean-start validation attempt lacks its per-case classification')
    require(attempted_retirements == retired_ids, 'Retired clean-start cases are missing from validation history')


def validate_melee_reservation(reservation):
    require(reservation.get('schemaVersion') == 1 and reservation.get('episode') == 1 and
            reservation.get('operation') == 'creature-melee' and
            reservation.get('status') in ('reserved-not-run', 'reserved-awaiting-validation', 'validated') and
            reservation.get('reservedAfterCommit') and len(reservation.get('cases', [])) == 32,
            'Invalid reserved melee corpus')
    cases = reservation['cases']
    seeds = [case.get('seed') for case in cases]
    require(all(type(seed) is int and 0 <= seed <= 0xffffffff for seed in seeds) and len(set(seeds)) == 32,
            'Reserved melee corpus needs 32 distinct unsigned seeds')
    require(all(type(case.get('species')) is int and 0 <= case['species'] < 77 and
                type(case.get('descriptorIndex')) is int and 0 <= case['descriptorIndex'] < 8 and
                type(case.get('actorRoll')) is int and 0 <= case['actorRoll'] <= 5 and
                type(case.get('playerHealth')) is int and 1 <= case['playerHealth'] <= 32767 and
                type(case.get('playerMaximum')) is int and case['playerHealth'] <= case['playerMaximum'] <= 32767 and
                type(case.get('defense')) is int and -32768 <= case['defense'] <= 32767 and
                case.get('resistance') in (-1, 0, 1) and type(case.get('difficulty')) is int and
                0 <= case['difficulty'] <= 3 and type(case.get('playerX')) is int and
                2 <= case['playerX'] <= 61 and type(case.get('playerY')) is int and
                2 <= case['playerY'] <= 61 for case in cases), 'Invalid reserved melee input dimensions')
    require(len({(case['species'], case['descriptorIndex']) for case in cases}) >= 24 and
            reservation.get('limitations'), 'Reserved melee corpus lacks varied branches or limitations')
    if reservation['status'] == 'validated':
        result = reservation.get('validation', {})
        require(result.get('status') == 'all-gameplay-comparisons-match' and result.get('casesPassed') == 32 and
                type(result.get('randomDraws')) is int and result['randomDraws'] > 0 and
                result.get('validatedByCommit'), 'Held-out melee validation result is incomplete')


def validate_melee_index36_reservation(reservation):
    cases = reservation.get('cases', [])
    require(reservation.get('schemaVersion') == 1 and reservation.get('episode') == 1 and
            reservation.get('operation') == 'creature-melee-native-effect-switch-upper-bound' and
            reservation.get('status') in ('reserved-not-run', 'validated') and
            reservation.get('reservedAfterCommit') and len(cases) == 4 and
            len({case.get('id') for case in cases}) == 4 and
            all(type(case.get('seed')) is int and 0 <= case['seed'] <= 0xffffffff and
                case.get('descriptorIndex') == 36 and type(case.get('flags')) is int and
                0 <= case['flags'] <= 255 and type(case.get('hitByte')) is int and
                0 <= case['hitByte'] <= 255 and type(case.get('damageByte')) is int and
                0 <= case['damageByte'] <= 255 and case.get('resistance') in (-1, 0, 1) and
                type(case.get('charge')) is bool for case in cases) and
            len({case['seed'] for case in cases}) == 4 and len({case['hitByte'] for case in cases}) >= 2 and
            reservation.get('inputDefinition') and reservation.get('coverageTarget') and
            reservation.get('policy') and reservation.get('limitations'),
            'Invalid held-out melee index36 boundary reservation')
    if reservation['status'] == 'validated':
        result = reservation.get('validation', {})
        require(result.get('status') == 'all-gameplay-comparisons-match' and
                result.get('casesPassed') == len(cases) and type(result.get('orderedRandomDraws')) is int and
                result.get('orderedRandomDraws') > 0 and result.get('validatedByCommit'),
                'Held-out melee index36 validation is incomplete')


def validate_multiple_due_creatures_reservation(reservation):
    cases = reservation.get('cases', [])
    require(reservation.get('schemaVersion') == 1 and reservation.get('episode') == 1 and
            reservation.get('operation') == 'scheduler ordering with multiple simultaneously due creatures' and
            reservation.get('status') in ('reserved-not-run', 'validated') and
            reservation.get('reservedAfterCommit') and reservation.get('reservedBeforeDifferential') is True and
            len(cases) == 4 and len({case.get('seed') for case in cases}) == 4 and
            all(type(case.get('seed')) is int and 0 <= case['seed'] <= 0xffffffff and
                case.get('floor') in (3, 4) and case.get('difficulty') in range(4) and
                len(case.get('attributes', [])) == 4 and sum(case['attributes']) == 230 and
                case.get('actorDeadlines') in ('same', 'first-then-second', 'second-then-first') for case in cases),
            'Invalid multiple-due-creature held-out reservation')
    if reservation['status'] == 'validated':
        result = reservation.get('validation', {})
        require(result.get('status') == 'all-gameplay-comparisons-match' and result.get('casesPassed') == 4 and
                type(result.get('orderedRandomDraws')) is int and result.get('validatedByCommit'),
                'Multiple-due-creature validation result is incomplete')


def validate_default_flag80_reservations(retired, validated):
    require(retired.get('schemaVersion') == 1 and retired.get('episode') == 1 and
            retired.get('operation') == 'default sleeper flag80 bypasses wake roll and proceeds through wrapped due turn' and
            retired.get('status') == 'retired' and retired.get('reservedAfterCommit') and
            retired.get('validation', {}).get('status') == 'retired-native-instruction-budget',
            'Invalid retired default flag80 reservation')
    transform = validated.get('transform', {})
    require(validated.get('schemaVersion') == 1 and validated.get('episode') == 1 and
            validated.get('operation') == 'default sleeper flag80 deterministic wake and due activity across clock wrap' and
            validated.get('status') == 'validated' and validated.get('reservedAfterCommit') and
            transform.get('sleeperFlags') == '0x0080' and transform.get('stopOnActivity') is True and
            type(transform.get('randomSeed')) is str and transform.get('elapsed') == 30,
            'Invalid validated default flag80 reservation')
    result = validated.get('validation', {})
    require(result.get('status') == 'all-gameplay-comparisons-match' and result.get('casesPassed') == 1 and
            result.get('orderedRandomDraws') == 6 and
            result.get('draws') == [[100, 83], [6, 1], [6, 1], [6, 0], [100, 68], [3, 0]] and
            result.get('sleeperFlags') == '0x008f' and result.get('resultClock') == '0x00000066' and
            result.get('validatedByCommit') and result.get('owningTest'),
            'Validated default flag80 result is incomplete')


def validate_custom_handler_reservation(reservation):
    handlers = {'glob': 10, 'gruesome-troll': 96, 'giant-bat': 96, 'manticore': 25}
    cases = reservation.get('cases', [])
    require(reservation.get('schemaVersion') == 1 and reservation.get('episode') == 1 and
            reservation.get('operation') == 'custom-creature-turn' and
            reservation.get('status') in ('reserved-not-run', 'validated') and
            reservation.get('reservedAfterCommit') and len(cases) == 32,
            'Invalid reserved custom-handler corpus')
    seeds = [case.get('seed') for case in cases]
    require(all(type(seed) is int and 0 <= seed <= 0xffffffff for seed in seeds) and len(set(seeds)) == 32,
            'Reserved custom-handler corpus needs 32 distinct unsigned seeds')
    require(all(case.get('handler') in handlers and type(case.get('traceIndex')) is int and
                0 <= case['traceIndex'] < handlers[case['handler']] and
                case.get('actorHealth') in ('minimum', 'maximum') and
                type(case.get('playerHealth')) is int and 1 <= case['playerHealth'] <= 32767 and
                type(case.get('playerMaximum')) is int and case['playerHealth'] <= case['playerMaximum'] <= 32767 and
                type(case.get('defense')) is int and -32768 <= case['defense'] <= 32767 and
                case.get('resistance') in (-1, 0, 1) and type(case.get('difficulty')) is int and
                0 <= case['difficulty'] <= 3 and type(case.get('fatigue')) is int and
                0 <= case['fatigue'] <= 255 for case in cases), 'Invalid reserved custom-handler input dimensions')
    require({case['handler'] for case in cases} == set(handlers) and
            all(sum(case['handler'] == handler for case in cases) == 8 for handler in handlers) and
            reservation.get('policy') and reservation.get('limitations'),
            'Reserved custom-handler corpus lacks balanced coverage or provenance')
    if reservation['status'] == 'validated':
        result = reservation.get('validation', {})
        require(result.get('status') == 'all-gameplay-comparisons-match' and result.get('casesPassed') == 32 and
                type(result.get('randomDraws')) is int and result['randomDraws'] > 0 and
                result.get('validatedByCommit'), 'Held-out custom-handler validation result is incomplete')


def validate_manticore_viewport_bypass_reservation(reservation):
    cases = reservation.get('cases', [])
    seeds = [case.get('seed') for case in cases]
    require(reservation.get('schemaVersion') == 1 and reservation.get('episode') == 1 and
            reservation.get('operation') == 'custom-creature-manticore-viewport-bypass' and
            reservation.get('status') in ('reserved-not-run', 'validated') and
            reservation.get('reservedAfterCommit') and len(cases) == 4 and
            all(case.get('handler') == 'manticore' and case.get('traceIndex') == 0 and
                case.get('playerOffset') in ([1, 0], [2, 0]) and case.get('id') for case in cases) and
            {tuple(case['playerOffset']) for case in cases} == {(1, 0), (2, 0)} and
            len({case['id'] for case in cases}) == 4 and
            all(type(seed) is int and 0 <= seed <= 0xffffffff for seed in seeds) and len(set(seeds)) == 4 and
            reservation.get('inputDefinition') and reservation.get('coverageTarget') and
            reservation.get('policy') and reservation.get('limitations'),
            'Invalid Manticore viewport-bypass reservation')
    if reservation['status'] == 'validated':
        result = reservation.get('validation', {})
        require(result.get('status') == 'all-gameplay-comparisons-match' and
                result.get('casesPassed') == len(cases) and result.get('viewportBypassAttacks') > 0 and
                type(result.get('orderedRandomDraws')) is int and result.get('validatedByCommit'),
                'Manticore viewport-bypass validation is incomplete')


def validate_world_effect_7c_reservation(reservation):
    cases = reservation.get('cases', [])
    require(reservation.get('schemaVersion') == 1 and reservation.get('episode') == 1 and
            reservation.get('operation') == 'world-effect-0x7c-thief-summon' and
            reservation.get('status') in ('reserved-not-run', 'validated') and
            reservation.get('reservedAfterCommit') and len(cases) == 8 and
            {case.get('traceIndex') for case in cases} == {21, 22, 23, 24} and
            {case.get('elapsed') for case in cases} == {1, 600} and
            {case.get('expectedSpawn') for case in cases if case['elapsed'] == 600} == {True, False} and
            len({case.get('id') for case in cases}) == 8 and
            all(type(case.get('seed')) is int and 0 <= case['seed'] <= 0xffffffff for case in cases) and
            len({case['seed'] for case in cases}) == 8 and reservation.get('inputDefinition') and
            reservation.get('coverageTarget') and reservation.get('policy') and reservation.get('limitations'),
            'Invalid world-effect 0x7c held-out reservation')
    if reservation['status'] == 'validated':
        result = reservation.get('validation', {})
        require(result.get('status') == 'all-gameplay-comparisons-match' and
                result.get('casesPassed') == len(cases) and result.get('spawnCases') == 2 and
                type(result.get('orderedRandomDraws')) is int and result.get('validatedByCommit'),
                'World-effect 0x7c validation is incomplete')


def validate_world_effect_7c_explicit_species_reservation(reservation):
    cases = reservation.get('cases', [])
    require(reservation.get('schemaVersion') == 1 and reservation.get('episode') == 1 and
            reservation.get('operation') == 'world-effect-0x7c-explicit-species-group-overflow' and
            reservation.get('status') in ('reserved-not-run', 'validated') and
            reservation.get('reservedAfterCommit') and len(cases) == 4 and
            {case.get('group') for case in cases} == {17, 0x1234, 0xfffe} and
            {case.get('traceIndex') for case in cases} == {21, 24} and
            {case.get('species') for case in cases} == {17, 36, 54} and
            all(case.get('elapsed') == 600 and case.get('id') and
                type(case.get('seed')) is int and 0 <= case['seed'] <= 0xffffffff for case in cases) and
            len({case['id'] for case in cases}) == len(cases) and
            len({case['seed'] for case in cases}) == len(cases) and
            reservation.get('inputDefinition') and reservation.get('coverageTarget') and
            reservation.get('policy') and reservation.get('limitations'),
            'Invalid explicit-species world-effect 0x7c reservation')
    if reservation['status'] == 'validated':
        result = reservation.get('validation', {})
        require(result.get('status') == 'all-gameplay-comparisons-match' and
                result.get('casesPassed') == len(cases) and result.get('validatedByCommit'),
                'Explicit-species world-effect 0x7c validation is incomplete')


def validate_rune_return_expiry_reservation(reservation):
    cases = reservation.get('cases', [])
    require(reservation.get('schemaVersion') == 1 and reservation.get('episode') == 1 and
            reservation.get('operation') == 'episode-one-rune-return-expiry-selector-and-transition-call' and
            reservation.get('status') == 'validated' and reservation.get('reservedAfterCommit') == '9717130' and
            len(cases) == 6 and len({case.get('id') for case in cases}) == 6 and
            len({case.get('nativeTrace') for case in cases}) == 6,
            'Invalid Rune of Return expiry reservation')
    require(all(type(case.get('sourceLevel')) is int and 0 <= case['sourceLevel'] <= 20 and
                all(type(floor) is int and 3 <= floor <= 20 for floor in case.get('cachedFloors', [])) and
                (case.get('expectedDestination') is None or type(case['expectedDestination']) is int and
                 2 <= case['expectedDestination'] <= 20) and type(case.get('expectedBlocker')) is bool
                for case in cases), 'Invalid Rune of Return expiry input')
    result = reservation.get('validation', {})
    require(result.get('cases') == 6 and result.get('nativeSelectorAndExpiryAssertions') == 'pass' and
            result.get('nativeCachePayloadRestoration') == 'not established' and result.get('validatedByCommit'),
            'Rune of Return expiry validation result is incomplete')
    require(reservation.get('knownHarnessLimit'), 'Rune of Return expiry harness limit is undocumented')


def validate_effect_23_27_reservation(reservation):
    cases = reservation.get('cases', [])
    require(reservation.get('schemaVersion') == 1 and reservation.get('episode') == 1 and
            reservation.get('operation') == 'effect-callbacks-0x23-through-0x27-direct-and-expiry-resistance' and
            reservation.get('status') in ('reserved-not-run', 'validated') and
            reservation.get('reservedAfterCommit') == 'b9141aa' and len(cases) == 25 and
            len({case.get('id') for case in cases}) == 25 and
            {case.get('effectType') for case in cases} == set(range(0x23, 0x28)),
            'Invalid 0x23-0x27 resistance held-out reservation')
    require(all(type(case.get('subtract')) is bool and type(case.get('resistance')) is int and
                -32768 <= case['resistance'] <= 32767 and type(case.get('parameter')) is int and
                0 <= case['parameter'] <= 0xffff and type(case.get('arg0')) is int and
                0 <= case['arg0'] <= 0xffff and type(case.get('arg1')) is int and 0 <= case['arg1'] <= 0xffff
                for case in cases) and all(sum(case['effectType'] == effect for case in cases) == 5
                for effect in range(0x23, 0x28)) and reservation.get('inputDefinition') and
            reservation.get('coverageTarget') and reservation.get('policy') and reservation.get('limitations'),
            'Invalid reserved 0x23-0x27 inputs')
    if reservation['status'] == 'validated':
        result = reservation.get('validation', {})
        require(result.get('status') == 'all-gameplay-comparisons-match' and result.get('casesPassed') == 25 and
                result.get('orderedRandomDraws') == 0 and result.get('validatedByCommit'),
                '0x23-0x27 resistance validation result is incomplete')


def validate_effect_28_2d_reservation(reservation):
    cases = reservation.get('cases', [])
    require(reservation.get('schemaVersion') == 1 and reservation.get('episode') == 1 and
            reservation.get('operation') == 'effect-callbacks-0x28-through-0x2d-direct-and-expiry-resistance' and
            reservation.get('status') in ('reserved-not-run', 'validated') and
            reservation.get('reservedAfterCommit') == 'a95a664' and len(cases) == 30 and
            len({case.get('id') for case in cases}) == 30 and
            {case.get('effectType') for case in cases} == set(range(0x28, 0x2e)),
            'Invalid 0x28-0x2d resistance held-out reservation')
    require(all(type(case.get('subtract')) is bool and -32768 <= case.get('resistance', -32769) <= 32767 and
                type(case.get('parameter')) is int and 0 <= case['parameter'] <= 0xffff and
                type(case.get('arg0')) is int and 0 <= case['arg0'] <= 0xffff and
                type(case.get('arg1')) is int and 0 <= case['arg1'] <= 0xffff for case in cases) and
            all(sum(case['effectType'] == effect for case in cases) == 5 for effect in range(0x28, 0x2e)) and
            reservation.get('inputDefinition') and reservation.get('coverageTarget') and reservation.get('policy') and
            reservation.get('limitations'), 'Invalid reserved 0x28-0x2d inputs')
    if reservation['status'] == 'validated':
        result = reservation.get('validation', {})
        require(result.get('status') == 'all-gameplay-comparisons-match' and result.get('casesPassed') == 30 and
                result.get('orderedRandomDraws') == 0 and result.get('validatedByCommit'),
                '0x28-0x2d resistance validation result is incomplete')


def validate_world_effect_7d_reservation(reservation):
    cases = reservation.get('cases', [])
    require(reservation.get('schemaVersion') == 1 and reservation.get('episode') == 1 and
            reservation.get('operation') == 'world-effect-0x7d-group9-summon' and
            reservation.get('reservedBeforeDifferential') is True and
            reservation.get('status') in ('reserved-not-run', 'validated') and
            reservation.get('reservedAfterCommit') and len(cases) == 13 and
            {case.get('traceIndex') for case in cases} == {21, 22, 23, 24} and
            {case.get('elapsed') for case in cases} == {1, 600} and
            len({case.get('id') for case in cases}) == 13 and
            all(type(case.get('seed')) is int and 0 <= case['seed'] <= 0xffffffff and
                type(case.get('expectedSpawn')) is bool for case in cases) and
            {case.get('expectedRejectedSpecies') for case in cases if 'expectedRejectedSpecies' in case} == {49, 50} and
            {case.get('expectedSpecies') for case in cases if 'expectedSpecies' in case} == {42, 43, 44, 45, 47} and
            len({case['seed'] for case in cases}) == 13 and
            all(not case['expectedSpawn'] for case in cases if case['elapsed'] == 1) and
            {case['expectedSpawn'] for case in cases if case['elapsed'] == 600} == {True, False} and
            reservation.get('inputDefinition') and reservation.get('coverageTarget') and
            reservation.get('policy') and reservation.get('limitations'),
            'Invalid world-effect 0x7d held-out reservation')
    if reservation['status'] == 'validated':
        result = reservation.get('validation', {})
        require(result.get('status') == 'all-gameplay-comparisons-match' and
                result.get('casesPassed') == len(cases) and result.get('spawnCases') == 7 and
                type(result.get('orderedRandomDraws')) is int and result.get('validatedByCommit'),
                'World-effect 0x7d validation is incomplete')


def validate_shield_callback_reservation(reservation):
    cases = reservation.get('cases', [])
    require(reservation.get('schemaVersion') == 1 and reservation.get('episode') == 1 and
            reservation.get('operation') == 'world-effect-0x69-index-0x05-shield' and
            reservation.get('status') in ('reserved-not-run', 'validated') and
            reservation.get('reservedAfterCommit') and reservation.get('reservedBeforeDifferential') and len(cases) == 4,
            'Invalid held-out Shield callback corpus')
    require(len({case.get('seed') for case in cases}) == 4 and
            all(type(case.get('seed')) is int and 0 <= case['seed'] <= 0xffffffff and
                case.get('layers') in (0, 1) and type(case.get('queuedLayers')) is int and
                0 <= case['queuedLayers'] <= 4 and type(case.get('animation')) is bool and
                type(case.get('start')) is int and type(case.get('step')) is int for case in cases) and
            {case['layers'] + case['queuedLayers'] for case in cases} == {0, 4, 5} and
            any(case['animation'] and case['layers'] + case['queuedLayers'] < 5 for case in cases),
            'Held-out Shield callback cases lack valid layer/cap/animation coverage')
    if reservation['status'] == 'validated':
        result = reservation.get('validation', {})
        require(result.get('status') == 'all-gameplay-comparisons-match' and result.get('casesPassed') == 4 and
                type(result.get('orderedRandomDraws')) is int and result['orderedRandomDraws'] > 0 and
                result.get('validatedByCommit'), 'Held-out Shield callback result is incomplete')


def validate_detect_monsters_callback_reservation(reservation):
    cases = reservation.get('cases', [])
    require(reservation.get('schemaVersion') == 1 and reservation.get('episode') == 1 and
            reservation.get('operation') == 'world-effect-0x69-index-0x08-detect-monsters' and
            reservation.get('status') in ('reserved-not-run', 'validated') and
            reservation.get('reservedAfterCommit') and reservation.get('reservedBeforeDifferential') and len(cases) == 4,
            'Invalid held-out Detect Monsters callback corpus')
    require(len({case.get('seed') for case in cases}) == 4 and
            all(type(case.get('seed')) is int and 0 <= case['seed'] <= 0xffffffff and
                type(case.get('initialMonsterResistance')) is int and -32768 <= case['initialMonsterResistance'] <= 32767 and
                (case.get('current') is None or len(case['current']) == 5) and
                isinstance(case.get('pending'), list) and all(len(effect) == 5 for effect in case['pending'])
                for case in cases) and
            {('empty' if case['current'] is None and not case['pending'] else
              'current' if case['current'] is not None and not case['pending'] else
              'pending' if case['current'] is None else 'mixed') for case in cases} == {'empty', 'current', 'pending', 'mixed'},
            'Held-out Detect Monsters cases lack resistance/queue-layout coverage')
    if reservation['status'] == 'validated':
        result = reservation.get('validation', {})
        require(result.get('status') == 'all-gameplay-comparisons-match' and result.get('casesPassed') == 4 and
                type(result.get('orderedRandomDraws')) is int and result.get('orderedRandomDraws') >= 0 and
                result.get('validatedByCommit'), 'Held-out Detect Monsters callback result is incomplete')


def validate_resistance_callback_reservation(reservation):
    cases = reservation.get('cases', [])
    require(reservation.get('schemaVersion') == 1 and reservation.get('episode') == 1 and
            reservation.get('operation') == 'world-effect-0x69-index-0x12-through-0x16-resistance' and
            reservation.get('status') in ('reserved-not-run', 'validated') and
            reservation.get('reservedAfterCommit') and reservation.get('reservedBeforeDifferential') and len(cases) == 5,
            'Invalid held-out resistance callback corpus')
    require([case.get('callback') for case in cases] == list(range(18, 23)) and
            len({case.get('seed') for case in cases}) == 5 and
            all(type(case.get('seed')) is int and 0 <= case['seed'] <= 0xffffffff and
                type(case.get('resistance')) is int and -32768 <= case['resistance'] <= 32767 and
                type(case.get('animation')) is bool for case in cases) and
            any(case['animation'] for case in cases) and any(not case['animation'] for case in cases),
            'Held-out resistance callback cases lack all five slots or animation gates')
    if reservation['status'] == 'validated':
        result = reservation.get('validation', {})
        require(result.get('status') == 'all-gameplay-comparisons-match' and result.get('casesPassed') == 5 and
                type(result.get('orderedRandomDraws')) is int and result['orderedRandomDraws'] > 0 and
                result.get('validatedByCommit'), 'Held-out resistance callback result is incomplete')


def validate_thief_escape_reservation(reservation):
    cases = reservation.get('cases', [])
    seeds = [case.get('seed') for case in cases]
    require(reservation.get('schemaVersion') == 1 and reservation.get('episode') == 1 and
            reservation.get('operation') == 'thief-escape-placement' and
            reservation.get('status') in ('reserved-not-run', 'validated') and
            reservation.get('reservedAfterCommit') and reservation.get('sourceScenario') == 'escape-and-arm-cooldown' and
            len(cases) >= 12, 'Invalid held-out Thief escape corpus')
    seed_only_cases = [case for case in cases if 'blockedRectangle' not in case]
    require(all(case.get('id') for case in cases) and len({case['id'] for case in cases}) == len(cases) and
            all(type(seed) is int and 0 <= seed <= 0xffffffff for seed in seeds) and
            len({case['seed'] for case in seed_only_cases}) == len(seed_only_cases),
            'Held-out Thief escape corpus needs unique IDs and unique seed-only cases')
    require(all('blockedRectangle' not in case or
                (isinstance(case['blockedRectangle'], list) and len(case['blockedRectangle']) == 4 and
                 all(type(value) is int and 0 <= value < 64 for value in case['blockedRectangle']) and
                 case['blockedRectangle'][0] <= case['blockedRectangle'][2] and
                 case['blockedRectangle'][1] <= case['blockedRectangle'][3]) for case in cases),
            'Held-out Thief map rectangles must be ordered map coordinates')
    require(reservation.get('coverageTarget') and reservation.get('inputDefinition'),
            'Held-out Thief escape corpus lacks a defined comparison target')
    if reservation['status'] == 'validated':
        result = reservation.get('validation', {})
        require(result.get('status') == 'all-gameplay-comparisons-match' and
                result.get('casesPassed') == len(cases) and type(result.get('randomDraws')) is int and
                result['randomDraws'] > 0 and result.get('validatedByCommit'),
                'Held-out Thief escape validation result is incomplete')


def validate_thief_escape_fallback_reservation(reservation):
    require(reservation.get('schemaVersion') == 1 and reservation.get('episode') == 1 and
            reservation.get('operation') == 'thief-escape-placement' and
            reservation.get('status') in ('reserved-not-run', 'validated') and reservation.get('reservedAfterCommit') and
            reservation.get('sourceScenario') == 'escape-and-arm-cooldown' and
            len(reservation.get('cases', [])) == 1 and
            reservation['cases'][0].get('id') == 'thief-escape-no-bounded-destination-fallback-held-out' and
            reservation['cases'][0].get('seed') == 268447116 and reservation.get('inputDefinition') and
            reservation.get('retiredInputs') and any(item.get('seed') == 268435456 for item in reservation['retiredInputs']),
            'Invalid reserved Thief no-candidate input or missing retired-input history')
    if reservation['status'] == 'validated':
        result = reservation.get('validation', {})
        require(result.get('status') == 'all-gameplay-comparisons-match' and
                result.get('casesPassed') == 1 and result.get('randomDraws', 0) > 0 and
                result.get('validatedByCommit'), 'Thief no-candidate validation result is incomplete')


def validate_thief_escape_topology_reservation(reservation):
    cases = reservation.get('cases', [])
    require(reservation.get('schemaVersion') == 1 and reservation.get('episode') == 1 and
            reservation.get('operation') == 'thief-escape-placement' and
            reservation.get('status') in ('reserved-not-run', 'validated') and
            reservation.get('reservedAfterCommit') and reservation.get('sourceScenario') == 'escape-and-arm-cooldown' and
            {case.get('id') for case in cases} == {'thief-escape-north-wall', 'thief-escape-south-wall'} and
            all(type(case.get('seed')) is int and 0 <= case['seed'] <= 0xffffffff and
                isinstance(case.get('blockedRectangle'), list) and len(case['blockedRectangle']) == 4 and
                all(type(value) is int and 0 <= value < 64 for value in case['blockedRectangle']) and
                case['blockedRectangle'][0] <= case['blockedRectangle'][2] and
                case['blockedRectangle'][1] <= case['blockedRectangle'][3] for case in cases) and
            reservation.get('coverageTarget') and reservation.get('inputDefinition'),
            'Invalid held-out Thief topology corpus')
    if reservation['status'] == 'validated':
        result = reservation.get('validation', {})
        require(result.get('status') == 'all-gameplay-comparisons-match' and result.get('casesPassed') == 2 and
                result.get('randomDraws') == 16 and result.get('validatedByCommit'),
                'Held-out Thief topology validation result is incomplete')



def validate_clock_rebase_reservation(reservation):
    cases = reservation.get('cases', [])
    seeds = [case.get('seed') for case in cases]
    require(reservation.get('schemaVersion') == 1 and reservation.get('episode') == 1 and
            reservation.get('operation') == 'scheduler-clock-rebase' and
            reservation.get('status') in ('reserved-not-run', 'validated') and
            reservation.get('reservedAfterCommit') and len(cases) == 12,
            'Invalid held-out scheduler clock-rebase corpus')
    require(all(case.get('id') for case in cases) and len({case['id'] for case in cases}) == len(cases) and
            all(type(seed) is int and 0 <= seed <= 0xffffffff for seed in seeds) and len(set(seeds)) == len(cases),
            'Scheduler clock-rebase corpus needs unique IDs and unsigned seeds')
    require({(case.get('floor'), case.get('difficulty')) for case in cases} ==
            {(floor, difficulty) for floor in (3, 4, 5) for difficulty in range(4)} and
            {case.get('build') for case in cases} == {'steady', 'physical', 'mental'} and
            reservation.get('inputDefinition') and reservation.get('coverageTarget') and
            reservation.get('policy') and reservation.get('limitations'),
            'Scheduler clock-rebase corpus lacks the full floor/difficulty/build matrix or provenance')
    if reservation['status'] == 'validated':
        result = reservation.get('validation', {})
        require(result.get('status') == 'all-gameplay-comparisons-match' and
                result.get('casesPassed') == len(cases) and type(result.get('randomDraws')) is int and
                result.get('validatedByCommit'),
                'Scheduler clock-rebase validation result is incomplete')


def validate_calendar_rollover_reservation(reservation):
    cases = reservation.get('cases', [])
    seeds = [case.get('seed') for case in cases]
    require(reservation.get('schemaVersion') == 1 and reservation.get('episode') == 1 and
            reservation.get('operation') == 'scheduler-calendar-rollover' and
            reservation.get('status') in ('reserved-not-run', 'validated') and
            reservation.get('reservedAfterCommit') and len(cases) == 8,
            'Invalid held-out scheduler calendar-rollover corpus')
    require(all(case.get('id') for case in cases) and len({case['id'] for case in cases}) == len(cases) and
            all(type(seed) is int and 0 <= seed <= 0xffffffff for seed in seeds) and len(set(seeds)) == len(cases),
            'Scheduler calendar-rollover corpus needs unique IDs and unsigned seeds')
    require({(case.get('floor'), case.get('difficulty')) for case in cases} ==
            {(floor, difficulty) for floor in (3, 4) for difficulty in range(4)} and
            {case.get('build') for case in cases} == {'caster-fresh', 'warrior-fresh'} and
            reservation.get('inputDefinition') and reservation.get('coverageTarget') and
            reservation.get('policy') and reservation.get('limitations'),
            'Scheduler calendar-rollover corpus lacks its floor/difficulty/build matrix or provenance')
    if reservation['status'] == 'validated':
        result = reservation.get('validation', {})
        require(result.get('status') == 'all-gameplay-comparisons-match' and
                result.get('casesPassed') == len(cases) and type(result.get('randomDraws')) is int and
                result.get('validatedByCommit'),
                'Scheduler calendar-rollover validation result is incomplete')


def validate_mixed_expiry_callbacks_reservation(reservation):
    cases = reservation.get('cases', [])
    variants = reservation.get('variants', [])
    expected_world_types = {0x39, 0x3c, 0x40, 0x5d, 0x5f, 0x64}
    require(reservation.get('schemaVersion') == 1 and reservation.get('episode') == 1 and
            reservation.get('operation') == 'calendar mixed callback ordering and pending queue promotion' and
            reservation.get('status') in ('reserved-not-run', 'validated') and
            reservation.get('reservedAfterCommit') and len(cases) == 8 and len(variants) == 6,
            'Invalid mixed expiry callback reservation')
    require({(case.get('floor'), case.get('difficulty')) for case in cases} ==
            {(floor, difficulty) for floor in (3, 4) for difficulty in range(4)} and
            len({case.get('seed') for case in cases}) == 8 and
            {variant.get('worldCurrent', [None, None])[1] for variant in variants} == expected_world_types and
            all(len(variant.get(key, [])) == 5 for variant in variants
                for key in ('worldCurrent', 'worldPending', 'playerCurrent', 'playerPending', 'fastDamage', 'slowDamage')) and
            reservation.get('stateSetup') and reservation.get('coverageTarget') and
            reservation.get('comparisonExclusions') == [] and reservation.get('policy') and reservation.get('limitations'),
            'Mixed expiry callback reservation lacks its strata, tuple matrix, or comparison contract')
    if reservation['status'] == 'validated':
        result = reservation.get('validation', {})
        require(result.get('status') == 'all-gameplay-comparisons-match' and
                result.get('casesPassed') == len(cases) * len(variants) and
                type(result.get('orderedRandomDraws')) is int and result.get('validatedByCommit'),
                'Mixed expiry callback validation result is incomplete')


def validate_custom_due_reservation(reservation):
    cases = reservation.get('cases', [])
    seeds = [case.get('seed') for case in cases]
    handlers = {'glob', 'gruesome-troll', 'giant-bat', 'manticore'}
    require(reservation.get('schemaVersion') == 1 and reservation.get('episode') == 1 and
            reservation.get('operation') == 'custom-creature-due-gating' and
            reservation.get('status') in ('reserved-not-run', 'validated') and
            reservation.get('reservedAfterCommit') and len(cases) == 8,
            'Invalid held-out custom-creature due-gating corpus')
    require(all(case.get('id') for case in cases) and len({case['id'] for case in cases}) == len(cases) and
            all(type(seed) is int and 0 <= seed <= 0xffffffff for seed in seeds) and len(set(seeds)) == len(cases),
            'Custom due-gating corpus needs unique IDs and unsigned seeds')
    require({case.get('handler') for case in cases} == handlers and
            all(sum(case['handler'] == handler for case in cases) == 2 for handler in handlers) and
            all({case['due'] for case in cases if case['handler'] == handler} == {True, False} for handler in handlers) and
            all(case.get('traceIndex') == 0 for case in cases) and reservation.get('inputDefinition') and
            reservation.get('coverageTarget') and reservation.get('policy') and reservation.get('limitations'),
            'Custom due-gating corpus lacks balanced handler/due coverage or provenance')
    if reservation['status'] == 'validated':
        result = reservation.get('validation', {})
        require(result.get('status') == 'all-gameplay-comparisons-match' and
                result.get('casesPassed') == len(cases) and type(result.get('randomDraws')) is int and
                result.get('validatedByCommit'),
                'Custom due-gating validation result is incomplete')


def validate_effect_1_7_equipment_reservation(reservation):
    cases = reservation.get('cases', [])
    require(reservation.get('schemaVersion') == 1 and reservation.get('episode') == 1 and
            reservation.get('operation') == 'effect-callback-0x01-through-0x07-equipment-modes' and
            reservation.get('status') in ('reserved-not-run', 'validated') and
            reservation.get('reservedBeforeDifferential') is True and len(cases) == 14,
            'Invalid held-out equipment effect callback corpus')
    require(len({case.get('id') for case in cases}) == 14 and
            {(case.get('type'), case.get('subtract')) for case in cases} ==
            {(effect_type, subtract) for effect_type in range(1, 8) for subtract in (False, True)} and
            all(case.get('traceIndex') == 239 and type(case.get('parameter')) is int and
                0 <= case['parameter'] <= 0xffff and type(case.get('arg0')) is int and
                0 <= case['arg0'] <= 0xffff and type(case.get('arg1')) is int and
                0 <= case['arg1'] <= 0xffff and (case['type'] <= 3 and case['arg0'] == 0 or
                case['type'] >= 4 and case['arg0'] in (1, 2, 4, 5, 8, 10, 15)) for case in cases) and
            reservation.get('inputDefinition') and reservation.get('coverageTarget') and reservation.get('policy'),
            'Equipment effect callback corpus lacks its seven dispatch cases, modes, or valid inputs')
    if reservation['status'] == 'validated':
        result = reservation.get('validation', {})
        require(result.get('status') == 'all-gameplay-comparisons-match' and result.get('casesPassed') == 14 and
                result.get('orderedRandomDraws') == 0 and result.get('validatedByCommit'),
                'Equipment effect callback validation result is incomplete')


def validate_custom_turn_conditions_reservation(reservation):
    cases = reservation.get('cases', [])
    handlers = {'glob', 'gruesome-troll', 'giant-bat', 'manticore'}
    branches = {'sleeping-adjacent-due', 'awake-adjacent-due', 'awake-ranged-clear-due', 'awake-ranged-blocked-due'}
    def valid_case(case):
        branch = case['id'].removeprefix(case['handler'] + '-')
        return (type(case.get('seed')) is int and 0 <= case['seed'] <= 0xffffffff and
                case.get('traceIndex') == 0 and case.get('due') is True and
                case.get('awake') == branch.startswith('awake-') and
                case.get('playerOffset') == ([1, 0] if 'adjacent' in branch else [2, 0]) and
                case.get('blockedSight') == branch.endswith('blocked-due'))
    require(reservation.get('schemaVersion') == 1 and reservation.get('episode') == 1 and
            reservation.get('operation') == 'custom creature wake, range, sight and due gating' and
            reservation.get('status') in ('reserved-not-run', 'validated') and
            reservation.get('reservedAfterCommit') and len(cases) == 16,
            'Invalid custom creature condition reservation')
    require({case.get('handler') for case in cases} == handlers and
            all(sum(case['handler'] == handler for case in cases) == 4 for handler in handlers) and
            all({case['id'].removeprefix(handler + '-') for case in cases if case['handler'] == handler} == branches
                for handler in handlers) and
            all(valid_case(case) for case in cases) and len({case['seed'] for case in cases}) == len(cases) and
            reservation.get('inputDefinition') and reservation.get('coverageTarget') and
            reservation.get('policy') and reservation.get('limitations'),
            'Custom creature condition reservation lacks balanced branches or provenance')
    if reservation['status'] == 'validated':
        result = reservation.get('validation', {})
        require(result.get('status') == 'all-gameplay-comparisons-match' and
                result.get('casesPassed') == len(cases) and type(result.get('orderedRandomDraws')) is int and
                result.get('validatedByCommit'), 'Custom creature condition validation result is incomplete')

def validate_trap_poison_reservation(reservation):
    require(reservation.get('schemaVersion') == 1 and reservation.get('episode') == 1 and
            reservation.get('operation') == 'episode-one-level20-kind13-trap-to-slow-damage-scheduler' and
            reservation.get('status') in ('reserved', 'validated') and
            reservation.get('reservedAfterCommit') and reservation.get('policy'),
            'Invalid trap-to-scheduler reservation')
    cases = reservation.get('cases', [])
    require(len(cases) == 1 and cases[0].get('id') == 'level20-kind13-trap-slow-tick' and
            cases[0].get('sourceEvidence') == 'evidence/ghidra/dungeon-trap13-level20-episode-1.json.gz' and
            cases[0].get('sourceCaseIndex') == 0 and cases[0].get('elapsed') == 600 and
            cases[0].get('stateVariation') and reservation.get('comparison'),
            'Trap-to-scheduler reservation input changed or is incomplete')
    if reservation['status'] == 'validated':
        validation = reservation.get('validation', {})
        require(reservation.get('implementationCommit') and validation.get('owningTest') and
                validation.get('result') and validation.get('comparison'),
                'Trap-to-scheduler validation result is incomplete')

def validate_melee_poison_reservation(reservation):
    case = reservation.get('case', {})
    require(reservation.get('schemaVersion') == 1 and reservation.get('episode') == 1 and
            reservation.get('operation') == 'episode-one-creature-poison-attack-to-slow-damage-scheduler' and
            reservation.get('status') in ('reserved', 'validated') and
            reservation.get('reservedAfterCommit') and reservation.get('policy') and
            case.get('sourceEvidence') == 'evidence/ghidra/default-creature-scheduler-episode-1.json.gz' and
            case.get('traceIndex') == 0 and case.get('descriptor') == '030a8011' and
            case.get('schedulerElapsed') == 600 and case.get('stateVariation') and
            reservation.get('comparison'), 'Invalid creature-melee poison scheduler reservation')
    if reservation['status'] == 'validated':
        validation = reservation.get('validation', {})
        require(reservation.get('implementationCommit') and validation.get('owningTest') and
                validation.get('result') and validation.get('comparison'),
                'Creature-melee poison scheduler validation result is incomplete')

def validate_custom_ranged_reservation(reservation):
    cases = reservation.get('cases', [])
    handlers = {'glob', 'gruesome-troll', 'giant-bat', 'manticore'}
    seeds = [case.get('seed') for case in cases]
    require(reservation.get('schemaVersion') == 1 and reservation.get('episode') == 1 and
            reservation.get('operation') == 'custom-creature-ranged-visible-due-turn' and
            reservation.get('status') in ('reserved', 'validated') and
            reservation.get('reservedAfterCommit') and len(cases) == 4 and
            {case.get('handler') for case in cases} == handlers and
            len(set(seeds)) == 4 and all(type(seed) is int and 0 <= seed <= 0xffffffff for seed in seeds) and
            all(case.get('traceIndex') == 0 and case.get('relativePlayerPosition') == [2, 0] and
                case.get('active') is True and case.get('due') is True and case.get('visible') is True
                for case in cases) and reservation.get('policy') and reservation.get('inputDefinition') and
            reservation.get('coverageTarget') and reservation.get('limitations'),
            'Invalid held-out ranged custom-creature corpus')
    if reservation['status'] == 'validated':
        result = reservation.get('validation', {})
        require(result.get('casesPassed') == len(cases) and result.get('validatedByCommit') and
                result.get('limitations'), 'Ranged custom-creature validation result is incomplete')

def validate_reserved_literals(seeds, sources):
    reserved = set(seeds)
    number = re.compile(r'(?<!\w)(?:0[xX][0-9a-fA-F_]+|[0-9][0-9_]*)(?!\w)')
    for path, source in sources.items():
        for match in number.finditer(source):
            literal = match.group().replace('_', '')
            value = int(literal, 16) if literal.lower().startswith('0x') else int(literal)
            require(value not in reserved, f'Reserved seed literal in {path}')


def source_paths():
    paths = [ROOT / 'Program.cs']
    for folder in ('Game', 'Runtime', 'Recovery'):
        paths.extend((ROOT / folder).rglob('*.cs'))
    paths.extend((ROOT / 'analysis').glob('*.py'))
    paths.extend((ROOT / 'analysis/scripts').rglob('*.cs'))
    paths.extend((ROOT / 'analysis/scripts').rglob('*.py'))
    return paths


def validate(document):
    require(document.get('schemaVersion') == 1, 'Unknown ledger schema')
    require(document.get('episode') in (1, 2), 'Unknown episode')
    require(isinstance(document.get('entries'), list) and document['entries'], 'Empty ledger')
    ids = set()
    runner = (ROOT / 'Recovery/SelfTest.cs').read_text()
    for entry in document['entries']:
        require(REQUIRED <= entry.keys(), 'Missing ledger fields')
        require(entry['id'] not in ids, 'Duplicate ledger ID')
        ids.add(entry['id'])
        require(entry['status'] in STATUSES, 'Invalid status')
        require(entry['owner'] and entry['entryPoints'], 'Missing ownership or entry point')
        for field in ('nativeSegment', 'nativeAddress'):
            value = entry[field]
            require(isinstance(value, str) and len(value) == 4 and
                    all(c in '0123456789abcdefABCDEF' for c in value), f'Invalid {field}')
        for field in ('entryPoints', 'callers', 'dependencies', 'evidenceReferences',
                      'owningTests', 'missingOperations', 'knownDivergences'):
            require(isinstance(entry[field], list) and all(isinstance(v, str) and v.strip()
                    for v in entry[field]), f'Invalid {field}')
        require(entry['owningTests'], 'Missing owning tests')
        if entry['status'] != 'general':
            require(entry['missingOperations'], 'Missing native operation')
            require(all('needs more captures' not in op.lower() and 'different fingerprint' not in op.lower()
                        for op in entry['missingOperations']), 'Name a native operation')
        else:
            require(not entry['missingOperations'] and entry['lastVerifiedCommit'],
                    'General entry needs committed verification and no missing operations')
        if 'nativeRestrictions' in entry:
            rules = entry['nativeRestrictions']
            require(entry['status'] == 'general' and isinstance(rules, list) and rules,
                    'Native restrictions require a general operation')
            require(all(isinstance(rule, dict) and
                        all(isinstance(rule.get(key), str) and rule[key].strip()
                            for key in ('guard', 'nativeEntry', 'reason')) and
                        rule['nativeEntry'] in entry['entryPoints'] and
                        rule['guard'].endswith('// recovery-guard: ' + entry['id'])
                        for rule in rules), 'Invalid exact native restriction')
            require(len({rule['guard'] for rule in rules}) == len(rules), 'Duplicate native restriction')
        for test in entry['owningTests']:
            if test.startswith('analysis/'):
                path = (ROOT / test).resolve()
                require(path.is_relative_to((ROOT / 'analysis').resolve()) and path.is_file(), f'Missing test: {test}')
                require(test in (ROOT / 'analysis/validate_recovery.py').read_text(), f'Unregistered owning test: {test}')
            else:
                require((ROOT / 'Recovery' / (test + '.cs')).is_file(), f'Missing test: {test}')
                require(test + '.Run(' in runner, f'Unregistered owning test: {test}')
        for reference in entry['evidenceReferences']:
            require((ROOT / reference).is_file(), f'Missing evidence: {reference}')
    for entry in document['entries']:
        require(all(dep in ids for dep in entry['dependencies']), 'Unresolved ledger dependency')
        if entry['id'] == 'e1-fountain-command':
            from audit_effect_dispatch import SOURCE, fountain_inventory
            validate_fountain_inventory(entry, fountain_inventory(SOURCE.read_bytes()))
        if entry['id'] == 'e1-item-factory-dispatch':
            from audit_effect_dispatch import SOURCE, factory_inventory
            validate_factory_dispatch(entry, factory_inventory(SOURCE.read_bytes()))
        elif entry['id'] == 'e1-level-cache-transition':
            from audit_effect_dispatch import SOURCE, room_inventory
            validate_room_inventory(entry, room_inventory(SOURCE.read_bytes()))
        elif entry['id'] == 'e1-inventory-window-save':
            bindings = entry.get('sourceBindings', {})
            require(set(bindings) == {'Runtime/NativeApplicationSaveReader.cs', 'Runtime/NativeApplicationSavePrefix.cs',
                                      'Runtime/NativeInventoryWindows.cs', 'Game/InventoryStorage.cs'},
                    'Save format review requires all four codec files')
            validate_source_bindings(bindings)
    if document['episode'] == 1 and any(entry['id'].startswith('e1-effect-') for entry in document['entries']):
        dispatch = json.loads((ROOT / 'analysis/recovery/episode-1-effect-dispatch.json').read_text())
        cases = dispatch['cases']
        require(dispatch['nativeSegment'] == '1080' and dispatch['entry'] == '070a' and
                dispatch['slotCount'] == 166 and [case['effect'] for case in cases] == list(range(1, 167)),
                'Invalid native effect dispatch inventory')
        raw = b''.join(int(case['target'], 16).to_bytes(2, 'little') for case in cases)
        require(hashlib.sha256(raw).hexdigest() == dispatch['tableSha256'], 'Effect dispatch table checksum changed')
        effect_entries = {int(entry['id'].removeprefix('e1-effect-')): entry for entry in document['entries']
                          if entry['id'].startswith('e1-effect-')}
        require(set(effect_entries) == set(range(1, 167)),
                'Every native effect dispatch case must have a recovery ledger status')
        for entry in document['entries']:
            if not entry['id'].startswith('e1-effect-'):
                continue
            number = int(entry['id'].removeprefix('e1-effect-'))
            require(1 <= number <= 166, 'Effect case outside the native table')
            expected = f"1080:070a case 0x{number:02x} -> {cases[number - 1]['target']}"
            require(expected in entry['entryPoints'], f'Effect case target changed: {entry["id"]}')


def summary(documents):
    lines = ['# Recovery ledger', '', 'Generated from analysis/recovery/episode-*-ledger.json. Do not edit counts by hand.', '']
    for document in documents:
        lines += [f"## Episode {document['episode']}", '']
        lines += [', '.join(f"{status}: {sum(e['status'] == status for e in document['entries'])}"
                           for status in STATUSES), '', '| ID | Native entry | Routine | Status | Missing operations |',
                  '| --- | --- | --- | --- | --- |']
        for e in document['entries']:
            lines.append(f"| {e['id']} | {e['nativeSegment']}:{e['nativeAddress']} | {e['routine']} | {e['status']} | {'; '.join(e['missingOperations'])} |")
        factory = next((entry for entry in document['entries'] if entry['id'] == 'e1-item-factory-dispatch'), None)
        if factory is not None:
            cases = factory['dispatchCases']
            lines += ['', '### Item factory dispatch cases', '',
                      ', '.join(f"{status}: {sum(case['status'] == status for case in cases)}" for status in STATUSES), '',
                      '| Kind | Native jump target | Native callee | Status | Implementation |',
                      '| --- | --- | --- | --- | --- |']
            lines += [f"| {case['kind']} | 1068:{case['target']} | {case['nativeEntry']} | {case['status']} | {case['implementation']} |" for case in cases]
        fountain = next((entry for entry in document['entries'] if entry['id']=='e1-fountain-command'),None)
        if fountain is not None:
            cases=fountain['tableCases']
            lines += ['', '### Fountain table slots', '',
                      ', '.join(f"{status}: {sum(case['status']==status for case in cases)}" for status in STATUSES), '',
                      '| Category | Subtype | Native table entry | Effect | Parameter | Status |',
                      '| --- | --- | --- | --- | --- | --- |']
            lines += [f"| {c['category']} | {c['subtype']} | {c['nativeEntry']} | {c['effect']} | {c['parameter']} | {c['status']} |" for c in cases]
        rooms = next((entry.get('roomTableInventory') for entry in document['entries'] if 'roomTableInventory' in entry), None)
        if rooms is not None:
            lines += ['', '### Special-room definitions and fixed callers', '',
                      f"{len(rooms['definitions'])} definitions, {len(rooms['shapes'])} shapes, {len(rooms['fixedTables'])} level-table slots. Status is placement/application coverage, not data-reader completeness.", '',
                      '| Definition | Native table entry | Shape | Status |', '| --- | --- | --- | --- |']
            lines += [f"| {row['definition']} | {row['nativeEntry']} | {row['shape']} | {row['status']} |" for row in rooms['definitions']]
            lines += ['', '| Level | Table pointer | Fixed definitions |', '| --- | --- | --- |']
            lines += [f"| {row['level']} | 1050:{row['pointer']} | {', '.join(map(str, row['definitions']))} |" for row in rooms['fixedTables'] if row['definitions']]
        lines += ['']
    return '\n'.join(lines)


def main(write=False):
    reservation = json.loads((ROOT / 'analysis/recovery/episode-1-held-out-reservation.json').read_text())
    validate_reservation(reservation)
    clean_start_reservation = json.loads((ROOT / 'analysis/recovery/episode-1-clean-start-turns-held-out-reservation.json').read_text())
    validate_clean_start_turns_reservation(clean_start_reservation)
    melee_reservation = json.loads((ROOT / 'analysis/recovery/episode-1-melee-held-out-reservation.json').read_text())
    validate_melee_reservation(melee_reservation)
    melee_index36_reservation = json.loads((ROOT / 'analysis/recovery/episode-1-melee-index36-held-out-reservation.json').read_text())
    validate_melee_index36_reservation(melee_index36_reservation)
    multiple_due_reservation = json.loads((ROOT / 'analysis/recovery/episode-1-multiple-due-creatures-held-out-reservation.json').read_text())
    validate_multiple_due_creatures_reservation(multiple_due_reservation)
    custom_reservation = json.loads((ROOT / 'analysis/recovery/episode-1-custom-handler-held-out-reservation.json').read_text())
    validate_custom_handler_reservation(custom_reservation)
    manticore_bypass_reservation = json.loads((ROOT / 'analysis/recovery/episode-1-manticore-viewport-bypass-held-out-reservation.json').read_text())
    validate_manticore_viewport_bypass_reservation(manticore_bypass_reservation)
    world_effect_7c_reservation = json.loads((ROOT / 'analysis/recovery/episode-1-world-effect-7c-held-out-reservation.json').read_text())
    validate_world_effect_7c_reservation(world_effect_7c_reservation)
    world_effect_7c_explicit_species = json.loads((ROOT / 'analysis/recovery/episode-1-world-effect-7c-explicit-species-held-out-reservation.json').read_text())
    validate_world_effect_7c_explicit_species_reservation(world_effect_7c_explicit_species)
    effect_23_27_reservation = json.loads((ROOT / 'analysis/recovery/episode-1-effect-23-27-held-out-reservation.json').read_text())
    validate_effect_23_27_reservation(effect_23_27_reservation)
    effect_28_2d_reservation = json.loads((ROOT / 'analysis/recovery/episode-1-effect-28-2d-held-out-reservation.json').read_text())
    validate_effect_28_2d_reservation(effect_28_2d_reservation)
    world_effect_7d_reservation = json.loads((ROOT / 'analysis/recovery/episode-1-world-effect-7d-held-out-reservation.json').read_text())
    validate_world_effect_7d_reservation(world_effect_7d_reservation)
    rune_return_expiry = json.loads((ROOT / 'analysis/recovery/episode-1-rune-return-expiry-held-out-reservation.json').read_text())
    validate_rune_return_expiry_reservation(rune_return_expiry)
    shield_callback_reservation = json.loads((ROOT / 'analysis/recovery/episode-1-effect-69-index-05-held-out-reservation.json').read_text())
    validate_shield_callback_reservation(shield_callback_reservation)
    detect_monsters_callback_reservation = json.loads((ROOT / 'analysis/recovery/episode-1-effect-69-index-08-held-out-reservation.json').read_text())
    validate_detect_monsters_callback_reservation(detect_monsters_callback_reservation)
    resistance_callback_reservation = json.loads((ROOT / 'analysis/recovery/episode-1-effect-69-index-12-16-held-out-reservation.json').read_text())
    validate_resistance_callback_reservation(resistance_callback_reservation)
    thief_reservation = json.loads((ROOT / 'analysis/recovery/episode-1-thief-escape-held-out-reservation.json').read_text())
    validate_thief_escape_reservation(thief_reservation)
    thief_topology_reservation = json.loads((ROOT / 'analysis/recovery/episode-1-thief-escape-topology-held-out-reservation.json').read_text())
    validate_thief_escape_topology_reservation(thief_topology_reservation)
    thief_fallback_reservation = json.loads((ROOT / 'analysis/recovery/episode-1-thief-escape-fallback-held-out-reservation.json').read_text())
    validate_thief_escape_fallback_reservation(thief_fallback_reservation)
    clock_reservation = json.loads((ROOT / 'analysis/recovery/episode-1-clock-rebase-held-out-reservation.json').read_text())
    validate_clock_rebase_reservation(clock_reservation)
    calendar_reservation = json.loads((ROOT / 'analysis/recovery/episode-1-calendar-rollover-held-out-reservation.json').read_text())
    validate_calendar_rollover_reservation(calendar_reservation)
    mixed_expiry_callbacks = json.loads((ROOT / 'analysis/recovery/episode-1-mixed-expiry-callbacks-held-out-reservation.json').read_text())
    validate_mixed_expiry_callbacks_reservation(mixed_expiry_callbacks)
    custom_due_reservation = json.loads((ROOT / 'analysis/recovery/episode-1-custom-due-held-out-reservation.json').read_text())
    validate_custom_due_reservation(custom_due_reservation)
    effect_1_7_reservation = json.loads((ROOT / 'analysis/recovery/episode-1-effect-1-7-held-out-reservation.json').read_text())
    validate_effect_1_7_equipment_reservation(effect_1_7_reservation)
    custom_turn_conditions = json.loads((ROOT / 'analysis/recovery/episode-1-custom-turn-condition-held-out-reservation.json').read_text())
    validate_custom_turn_conditions_reservation(custom_turn_conditions)
    default_flag80_retired = json.loads((ROOT / 'analysis/recovery/episode-1-near-wrap-sleeping-default-flag80-reservation.json').read_text())
    default_flag80_reservation = json.loads((ROOT / 'analysis/recovery/episode-1-near-wrap-sleeping-default-flag80-activity-reservation.json').read_text())
    validate_default_flag80_reservations(default_flag80_retired, default_flag80_reservation)
    trap_poison_reservation = json.loads((ROOT / 'analysis/recovery/episode-1-trap-poison-scheduler-held-out-reservation.json').read_text())
    validate_trap_poison_reservation(trap_poison_reservation)
    melee_poison_reservation = json.loads((ROOT / 'analysis/recovery/episode-1-melee-poison-scheduler-held-out-reservation.json').read_text())
    validate_melee_poison_reservation(melee_poison_reservation)
    custom_ranged_reservation = json.loads((ROOT / 'analysis/recovery/episode-1-custom-ranged-held-out-reservation.json').read_text())
    validate_custom_ranged_reservation(custom_ranged_reservation)
    require(set(reservation['seeds']).isdisjoint(case['seed'] for case in melee_reservation['cases']),
            'Melee held-out seeds overlap the prepared-start corpus')
    require(set(reservation['seeds']).isdisjoint(case['seed'] for case in custom_reservation['cases']) and
            {case['seed'] for case in melee_reservation['cases']}.isdisjoint(case['seed'] for case in custom_reservation['cases']),
            'Custom-handler held-out seeds overlap another corpus')
    reserved_corpora = [reservation['seeds'], [case['seed'] for case in melee_reservation['cases']],
                        [case['seed'] for case in custom_reservation['cases']]]
    reserved_corpora.append([case['seed'] for case in manticore_bypass_reservation['cases']])
    reserved_corpora.append([case['seed'] for case in world_effect_7c_reservation['cases']])
    reserved_corpora.append([case['seed'] for case in world_effect_7c_explicit_species['cases']])
    reserved_corpora.append([case['seed'] for case in shield_callback_reservation['cases']])
    reserved_corpora.append([case['seed'] for case in detect_monsters_callback_reservation['cases']])
    reserved_corpora.append([case['seed'] for case in resistance_callback_reservation['cases']])
    reserved_corpora.append([case['seed'] for case in thief_reservation['cases']])
    reserved_corpora.append([case['seed'] for case in clock_reservation['cases']])
    reserved_corpora.append([case['seed'] for case in calendar_reservation['cases']])
    reserved_corpora.append([case['seed'] for case in custom_turn_conditions['cases']])
    reserved_corpora.append([int(default_flag80_reservation['transform']['randomSeed'], 16)])
    clean_start_seeds = [case['seed'] for case in clean_start_reservation['cases']]
    require(all(set(clean_start_seeds).isdisjoint(seeds) for seeds in reserved_corpora),
            'Clean-start held-out seeds overlap another corpus')
    reserved_corpora.append(clean_start_seeds)
    require(all(set(seeds).isdisjoint(case['seed'] for case in custom_due_reservation['cases']) for seeds in reserved_corpora),
            'Custom due-gating held-out seeds overlap another corpus')
    sources = {str(path.relative_to(ROOT)): path.read_text() for path in source_paths()}
    validate_reserved_literals(reservation['seeds'], sources)
    validate_reserved_literals([case['seed'] for case in melee_reservation['cases']], sources)
    validate_reserved_literals([case['seed'] for case in custom_reservation['cases']], sources)
    validate_reserved_literals([case['seed'] for case in manticore_bypass_reservation['cases']], sources)
    validate_reserved_literals([case['seed'] for case in world_effect_7c_reservation['cases']], sources)
    validate_reserved_literals([case['seed'] for case in world_effect_7c_explicit_species['cases']], sources)
    validate_reserved_literals([case['seed'] for case in shield_callback_reservation['cases']], sources)
    validate_reserved_literals([case['seed'] for case in detect_monsters_callback_reservation['cases']], sources)
    validate_reserved_literals([case['seed'] for case in resistance_callback_reservation['cases']], sources)
    validate_reserved_literals([case['seed'] for case in thief_reservation['cases']], sources)
    validate_reserved_literals([case['seed'] for case in clock_reservation['cases']], sources)
    validate_reserved_literals([case['seed'] for case in calendar_reservation['cases']], sources)
    validate_reserved_literals([case['seed'] for case in custom_due_reservation['cases']], sources)
    validate_reserved_literals([case['seed'] for case in custom_turn_conditions['cases']], sources)
    validate_reserved_literals([int(default_flag80_reservation['transform']['randomSeed'], 16)], sources)
    validate_reserved_literals([case['seed'] for case in clean_start_reservation['cases']], sources)
    paths = sorted((ROOT / 'analysis/recovery').glob('episode-*-ledger.json'))
    require(paths, 'No recovery ledgers found')
    documents = [json.loads(path.read_text()) for path in paths]
    for document in documents:
        validate(document)
    output = ROOT / 'analysis/RECOVERY_LEDGER.md'
    expected = summary(documents)
    if write:
        output.write_text(expected)
    else:
        require(output.read_text() == expected, 'Stale summary: run check_recovery_ledger.py --write-summary')
    print('PASS recovery ledgers and generated summary')


if __name__ == '__main__':
    import argparse
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--write-summary', action='store_true')
    main(parser.parse_args().write_summary)
