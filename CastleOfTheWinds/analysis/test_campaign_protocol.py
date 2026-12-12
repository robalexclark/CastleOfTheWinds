"""Protocol-only recorder tests; no game host execution."""
import hashlib
import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch
from analysis.record_public_campaign import CampaignRecorder, campaign_protocol_binding

PROFILE=dict(attributes=[72,20,72,66],female=False,startingSpell=4,difficulty=0,
             fixedClock='1993-08-07T14:22:09Z',maxReloads=40,maxCommands=20000,maxSeconds=14400)

class CampaignProtocolTests(unittest.TestCase):
    def test_death_checkpoint_keeps_a_strict_known_weapon_upgrade_without_resource_regression(self):
        from analysis.accept_episode_one_ending import death_recovery_checkpoint
        with tempfile.TemporaryDirectory() as directory:
            primary=Path(directory)/'deepest.sav';retreat=Path(directory)/'deepest-retreat-area2.sav'
            previous=dict(level=2,experience=12,health=16,mana=8,normalWeaponDamageScore=5)
            primary.write_bytes(b'earned-hammer');primary.with_suffix('.sav.json').write_text(json.dumps(previous))
            retreat.write_bytes(b'earned-staff')
            for changes,select in ((dict(normalWeaponDamageScore=6),True),
                    (dict(normalWeaponDamageScore=6,health=15),False),
                    (dict(normalWeaponDamageScore=6,mana=7),False),
                    (dict(normalWeaponDamageScore=6,experience=11),False),
                    (dict(normalWeaponDamageScore=6,level=1),False),
                    (dict(normalWeaponDamageScore=5),False),(dict(normalWeaponDamageScore=None),False)):
                with self.subTest(changes=changes):
                    retreat.with_suffix('.sav.json').write_text(json.dumps(previous|changes))
                    self.assertEqual(death_recovery_checkpoint(primary),retreat if select else primary)
            primary.with_suffix('.sav.json').write_text(json.dumps(previous|dict(normalWeaponDamageScore=None)))
            retreat.with_suffix('.sav.json').write_text(json.dumps(previous|dict(normalWeaponDamageScore=6)))
            self.assertEqual(death_recovery_checkpoint(primary),primary)

    def test_death_checkpoint_keeps_banked_xp_at_equal_health_and_mana(self):
        from analysis.accept_episode_one_ending import death_recovery_checkpoint
        with tempfile.TemporaryDirectory() as directory:
            primary=Path(directory)/'deepest.sav';retreat=Path(directory)/'deepest-retreat-area2.sav'
            for path,xp in ((primary,16),(retreat,17)):
                path.write_bytes(b'earned-save')
                path.with_suffix('.sav.json').write_text(json.dumps(dict(level=2,experience=xp,health=17,mana=9)))
            self.assertEqual(death_recovery_checkpoint(primary),retreat)

    def test_death_checkpoint_retains_deepest_when_retreat_is_weaker_or_has_no_xp_gain(self):
        from analysis.accept_episode_one_ending import death_recovery_checkpoint
        with tempfile.TemporaryDirectory() as directory:
            primary=Path(directory)/'deepest.sav';retreat=Path(directory)/'deepest-retreat-area2.sav'
            previous=dict(level=2,experience=16,health=17,mana=9)
            primary.write_bytes(b'earned-save');primary.with_suffix('.sav.json').write_text(json.dumps(previous))
            retreat.write_bytes(b'earned-retreat')
            for changes in (dict(experience=17,mana=8),dict(experience=17,health=16),
                            dict(experience=17,level=1),dict(experience=16)):
                with self.subTest(changes=changes):
                    retreat.with_suffix('.sav.json').write_text(json.dumps(previous|changes))
                    self.assertEqual(death_recovery_checkpoint(primary),primary)

    def test_death_checkpoint_missing_primary_does_not_bypass_missing_save_failure(self):
        from analysis.accept_episode_one_ending import death_recovery_checkpoint
        with tempfile.TemporaryDirectory() as directory:
            primary=Path(directory)/'deepest.sav'
            self.assertEqual(death_recovery_checkpoint(primary),primary)

    def setUp(self):
        temp=tempfile.TemporaryDirectory();self.addCleanup(temp.cleanup);self.root=Path(temp.name)
        (self.root/'analysis/recovery').mkdir(parents=True)
        self.controller=self.root/'analysis/controller.py';self.controller.write_text('pass\n')
        self.board=self.root/'analysis/recovery/board.json'
        from analysis.record_public_campaign import verify_protocol_source
        self.source_verifier=verify_protocol_source
        source_check=patch('analysis.record_public_campaign.verify_protocol_source');source_check.start();self.addCleanup(source_check.stop)
        self.protocol=dict(id='test',phaseDeadlineUtc='2030-01-01T00:00:00Z',sourceCommit='frozen-source',controller=dict(environment={},path='analysis/controller.py',sha256=hashlib.sha256(self.controller.read_bytes()).hexdigest(),files={'analysis/controller.py':hashlib.sha256(self.controller.read_bytes()).hexdigest()}),
            profiles=[dict(id='A',**{k:PROFILE[k] for k in ('attributes','female','startingSpell','fixedClock')},preferredSpell=5)],
            budgets=dict(recordedIntents=20000,loads=40,executionSeconds=14400),executionOrder=['A/D0','A/D1'],
            cases=[dict(id='A/D0',profileId='A',difficulty=0,stage=1,result=None),dict(id='A/D1',profileId='A',difficulty=1,stage=2,result=None)])
        for case in self.protocol['cases']:case['runDirectory']=str(self.root/'run')
        import os
        clean={k:v for k,v in os.environ.items() if not k.startswith(('COTW_','CASTLE_')) and k!='TZ'}
        environment=patch.dict(os.environ,clean,clear=True);environment.start();self.addCleanup(environment.stop)
        self.write_board()
    def write_board(self):self.board.write_text(json.dumps(dict(schemaVersion=1,protocol=self.protocol)))
    def binding(self,case='A/D0'):return campaign_protocol_binding(self.board,case,[self.controller])
    def recorder(self):return CampaignRecorder.create(self.root/'run',PROFILE,'http://127.0.0.1:1',protocol=self.binding())
    def sealed_parent(self):
        recorder=self.recorder()
        recorder.append(dict(kind='create-intent',body={k:PROFILE[k] for k in ('attributes','female','startingSpell','difficulty')}))
        raw=b'unit-test-native-save';digest=hashlib.sha256(raw).hexdigest()
        (recorder.folder/'saves'/'checkpoint.sav').write_bytes(raw)
        pointer=dict(save='checkpoint.sav',sha256=digest,sessionId='same-character')
        recorder.pointer_path.write_text(json.dumps(pointer))
        recorder.append(dict(kind='save-intent'))
        recorder.append(dict(kind='save-snapshot',name='checkpoint.sav',sha256=digest))
        recorder.append(dict(kind='execution-start',at=100))
        recorder.append(dict(kind='execution-stop',at=125))
        report=self.root/'final-report.json'
        report.write_text(json.dumps(dict(result='campaign-readiness-stop',winner=False,checkpoint=pointer,
            manifestSha256=hashlib.sha256((recorder.folder/'manifest.json').read_bytes()).hexdigest(),
            journalSHA256=hashlib.sha256(recorder.journal_path.read_bytes()).hexdigest())))
        archive=self.root/'archive';(archive/'analysis').mkdir(parents=True)
        (archive/'analysis/controller.py').write_bytes(self.controller.read_bytes())
        seal=dict(report=str(report),sha256=hashlib.sha256(report.read_bytes()).hexdigest(),
            manifestSha256=hashlib.sha256((recorder.folder/'manifest.json').read_bytes()).hexdigest(),
            journalSha256=hashlib.sha256(recorder.journal_path.read_bytes()).hexdigest(),checkpointSha256=digest,
            protocolSpecSha256=recorder.manifest['campaignProtocol']['protocolSpecSha256'],archiveRoot=str(archive))
        self.controller.write_text('new v2 controller')
        self.protocol['id']='test-v2'
        self.protocol['controller']['sha256']=hashlib.sha256(self.controller.read_bytes()).hexdigest()
        self.protocol['controller']['files']={'analysis/controller.py':self.protocol['controller']['sha256']}
        self.protocol['cases'][0].update(runDirectory=str(self.root/'v2/run'),continuationParent=seal)
        self.write_board()
        return recorder,seal

    def test_sealed_v2_import_preserves_parent_and_cumulative_budgets(self):
        parent,seal=self.sealed_parent();before=(parent.folder/'manifest.json').read_bytes(),parent.journal_path.read_bytes()
        with self.assertRaisesRegex(ValueError,'changed'):CampaignRecorder(parent.folder)
        with patch('analysis.record_public_campaign.__file__',str(self.root/'analysis/record_public_campaign.py')):
            child=CampaignRecorder.create_protocol_continuation(self.root/'v2/run',PROFILE,parent.base,self.binding())
            self.assertEqual(child.manifest['lineage']['creations'],1)
            self.assertEqual(child.manifest['lineage']['previousBudgetIntents'],2)
            self.assertEqual(child.execution_seconds(),25)
            with patch.object(child,'request',return_value=(200,json.dumps(dict(id='loaded-character',state=dict(area=2))).encode())):
                child.reload()
            self.assertEqual(sum(e['kind']=='reload-intent' for e in child.events()),1)
            self.assertEqual(child.manifest['lineage']['previousBudgetIntents']+sum(e['kind'].endswith('-intent') for e in child.events()),3)
            self.assertEqual((child.folder/'saves'/child.pointer()['save']).read_bytes(),b'unit-test-native-save')
            self.assertEqual((parent.folder/'manifest.json').read_bytes(),before[0]);self.assertEqual(parent.journal_path.read_bytes(),before[1])
            CampaignRecorder(child.folder)
            (Path(seal['archiveRoot'])/'analysis/controller.py').write_text('tampered')
            with self.assertRaisesRegex(ValueError,'Archived'):CampaignRecorder(child.folder)

    def test_imported_checkpoint_exists_before_first_controller_failure(self):
        from analysis.accept_episode_one_ending import initialize_imported_checkpoint
        parent,_=self.sealed_parent()
        with patch('analysis.record_public_campaign.__file__',str(self.root/'analysis/record_public_campaign.py')):
            child=CampaignRecorder.create_protocol_continuation(self.root/'v2/run',PROFILE,parent.base,self.binding())
            state=dict(area=2,x=7,y=8,health=12,maximumHealth=15,mana=1,maximumMana=4,level=2,wallet=300,
                bag=[dict(name='Potion',price=100)],equipment=[dict(name='Dagger',slot=2)])
            data=bytearray(65536);data[0x4d06:0x4d0a]=(123).to_bytes(4,'little')
            def request(method,path,*args):
                return 200,json.dumps(dict(id='loaded',state=state) if method=='POST' else dict(state=dict(data=data.hex()))).encode()
            with patch.object(child,'request',side_effect=request):
                loaded=child.reload()
                target=self.root/'v2/artifacts/deepest.sav'
                initialize_imported_checkpoint(child,loaded,target)
            # An immediate death/town handler can read the actual imported bytes
            # without requiring a successful first controller action or new save.
            self.assertEqual(target.read_bytes(),b'unit-test-native-save')
            meta=json.loads(target.with_suffix('.sav.json').read_text())
            self.assertEqual((meta['rank'],meta['area'],meta['experience']),(2,2,123))
            self.assertEqual(meta['position'],[7,8]);self.assertEqual(meta['health'],12)
            self.assertEqual(sum(e['kind']=='reload-intent' for e in child.events()),1)
            self.assertEqual(sum(e['kind']=='save-intent' for e in child.events()),0)

    def test_sealed_parent_rejects_unapproved_stop_and_changed_artifacts(self):
        _,seal=self.sealed_parent()
        with patch('analysis.record_public_campaign.__file__',str(self.root/'analysis/record_public_campaign.py')):
            for key in ('sha256','manifestSha256','journalSha256','checkpointSha256','protocolSpecSha256'):
                with self.subTest(key=key),self.assertRaises(ValueError):
                    CampaignRecorder.sealed_protocol_parent(dict(seal,**{key:'0'*64}))
            report=Path(seal['report']);doc=json.loads(report.read_text());doc['result']='training-budget-exhausted'
            report.write_text(json.dumps(doc));seal['sha256']=hashlib.sha256(report.read_bytes()).hexdigest()
            with self.assertRaisesRegex(ValueError,'exactly campaign-readiness-stop'):CampaignRecorder.sealed_protocol_parent(seal)

    def test_sealed_v2_changed_profile_deadline_or_budgets_refuse(self):
        parent,_=self.sealed_parent()
        with patch('analysis.record_public_campaign.__file__',str(self.root/'analysis/record_public_campaign.py')):
            frozen=self.binding()
            for change in (dict(phaseDeadlineUtc='2031-01-01T00:00:00Z'),dict(budgets=dict(frozen['budgets'],loads=41))):
                with self.assertRaisesRegex(ValueError,'cannot'):
                    CampaignRecorder.create_protocol_continuation(self.root/'v2/run',PROFILE,parent.base,dict(frozen,**change))
            with self.assertRaisesRegex(ValueError,'profile differs'):
                CampaignRecorder.create_protocol_continuation(self.root/'v2/run',dict(PROFILE,female=True),parent.base,frozen)

    def prepare_v4(self):
        from datetime import datetime,timedelta,timezone
        self.board=self.root/'analysis/recovery/episode-1-acceptance-v4.json'
        started=datetime.now(timezone.utc)-timedelta(minutes=1)
        self.protocol['phaseStartedUtc']=started.isoformat()
        self.protocol['phaseDeadlineUtc']=(started+timedelta(days=7)).isoformat()
        self.protocol['cases'][0]['registration']='registered'
        self.protocol['cases'][1]['registration']='reserved'
        preserved=[]
        for kind in ('attempt','seal'):
            path=self.root/(kind+'.json');path.write_text(kind)
            preserved.append(dict(kind=kind,path=str(path),sha256=hashlib.sha256(path.read_bytes()).hexdigest()))
        self.protocol['preservedAttempts']=preserved
        gate=self.root/'verified-gate.json'
        gate.write_text(json.dumps(dict(result='passed agreed full gate',source=self.protocol['sourceCommit'],
            acceptanceStarted=False,nativePassed={str(i):'ok' for i in range(656)},
            exclusions={str(i):'excluded' for i in range(171)},
            defaultReport=dict(sourceCommit=self.protocol['sourceCommit'],sourceUnchanged=True,assembliesUnchanged=True))))
        self.protocol['controller']['externalFiles']={str(gate):hashlib.sha256(gate.read_bytes()).hexdigest()}
        self.write_board()

    def test_v4_requires_case_registration_before_prior_winner_gate(self):
        self.prepare_v4()
        first=self.binding('A/D0')
        self.protocol['cases'][0]['registration']='reserved';self.write_board()
        with self.assertRaisesRegex(ValueError,'not registered'):
            self.binding('A/D0')
        self.protocol['cases'][0]['registration']='registered';self.write_board()
        with self.assertRaisesRegex(ValueError,'not registered'):
            self.binding('A/D1')
        self.protocol['cases'][1]['registration']='registered';self.write_board()
        with self.assertRaisesRegex(ValueError,'exactly one'):
            self.binding('A/D0')
        self.protocol['cases'][1]['registration']='reserved';self.write_board()
        self.assertEqual(first['protocolSpecSha256'],self.binding('A/D0')['protocolSpecSha256'])
        self.protocol['cases'][0]['registration']='completed'
        self.protocol['cases'][1]['registration']='registered';self.write_board()
        with self.assertRaisesRegex(ValueError,'Prior case has not completed'):
            self.binding('A/D1')

    def test_v4_binds_preserved_attempts_and_seals_and_rejects_continuation(self):
        self.prepare_v4()
        self.assertEqual(self.binding('A/D0')['caseId'],'A/D0')
        path=Path(self.protocol['preservedAttempts'][0]['path']);path.write_text('changed')
        with self.assertRaisesRegex(ValueError,'preserved'):
            self.binding('A/D0')
        path.write_text('attempt')
        self.protocol['cases'][0]['continuationParent']={'kind':'archived-candidate'};self.write_board()
        with self.assertRaisesRegex(ValueError,'new character'):
            self.binding('A/D0')

    def test_v4_requires_matching_green_gate_without_acceptance(self):
        self.prepare_v4()
        gate=Path(next(iter(self.protocol['controller']['externalFiles'])))
        doc=json.loads(gate.read_text());doc['acceptanceStarted']=True;gate.write_text(json.dumps(doc))
        self.protocol['controller']['externalFiles'][str(gate)]=hashlib.sha256(gate.read_bytes()).hexdigest();self.write_board()
        with self.assertRaisesRegex(ValueError,'gate'):
            self.binding('A/D0')

    def test_v4_phase_must_have_started_and_last_seven_days(self):
        from datetime import datetime,timedelta,timezone
        self.prepare_v4()
        start=datetime.now(timezone.utc)+timedelta(minutes=2)
        self.protocol['phaseStartedUtc']=start.isoformat()
        self.protocol['phaseDeadlineUtc']=(start+timedelta(days=7)).isoformat();self.write_board()
        with self.assertRaisesRegex(ValueError,'not started'):
            self.binding('A/D0')
        self.protocol['phaseStartedUtc']=(start-timedelta(days=1)).isoformat();self.write_board()
        with self.assertRaisesRegex(ValueError,'seven days'):
            self.binding('A/D0')

    def test_source_exclusion_is_only_the_exact_approved_board(self):
        verify_protocol_source=self.source_verifier
        with patch('analysis.record_public_campaign.subprocess.run') as run:
            run.return_value.returncode=0
            verify_protocol_source(self.root,'commit',self.root/'analysis/recovery/episode-1-acceptance-v2.json')
            self.assertEqual(run.call_args.args[0][-1],':(exclude)analysis/recovery/episode-1-acceptance-v2.json')
            verify_protocol_source(self.root,'commit',self.root/'analysis/recovery/episode-1-acceptance-v3.json')
            self.assertEqual(run.call_args.args[0][-1],':(exclude)analysis/recovery/episode-1-acceptance-v3.json')
            verify_protocol_source(self.root,'commit',self.root/'analysis/recovery/episode-1-acceptance-v4.json')
            self.assertEqual(run.call_args.args[0][-1],':(exclude)analysis/recovery/episode-1-acceptance-v4.json')
            verify_protocol_source(self.root,'commit',self.root/'analysis/recovery/episode-1-browser-continuation.json')
            self.assertEqual(run.call_args.args[0][-1],':(exclude)analysis/recovery/episode-1-browser-continuation.json')
            verify_protocol_source(self.root,'commit',self.root/'analysis/recovery/episode-1-acceptance-v3.json')
            self.assertEqual(run.call_args.args[0][-1],':(exclude)analysis/recovery/episode-1-acceptance-v3.json')
            for path in (self.root/'other/episode-1-acceptance-v2.json',self.root/'analysis/recovery/anything.json'):
                with self.assertRaisesRegex(ValueError,'Unexpected'):verify_protocol_source(self.root,'commit',path)

    def archived_parent(self):
        parent,seal=self.sealed_parent()
        report=Path(seal['report']);doc=json.loads(report.read_text())
        doc.update(result='campaign-blocked',campaignProtocol=parent.manifest['campaignProtocol'])
        report.write_text(json.dumps(doc))
        seal.update(kind='archived-candidate',outcome='campaign-blocked',sha256=hashlib.sha256(report.read_bytes()).hexdigest())
        self.protocol['id']='test-v3';self.protocol['phaseDeadlineUtc']='2031-01-01T00:00:00Z'
        self.protocol['amendment']=dict(previousPhaseDeadlineUtc='2030-01-01T00:00:00Z',
            parentReportSha256=seal['sha256'],reason='Correct the documented controller ownership and Load semantics')
        self.protocol['cases'][0]['continuationParent']=seal;self.write_board()
        return parent,seal

    def test_archived_reader_is_readonly_while_live_candidate_binding_remains_strict(self):
        parent,seal=self.archived_parent()
        before={p:p.read_bytes() for p in (parent.folder/'manifest.json',parent.journal_path,parent.pointer_path)}
        with patch('analysis.record_public_campaign.__file__',str(self.root/'analysis/record_public_campaign.py')):
            source=CampaignRecorder.sealed_protocol_parent(seal);historical=source['parent']
            self.assertEqual(source['lineage']['previousBudgetIntents'],2)
            self.assertEqual(source['lineage']['previousReloads'],0)
            self.assertEqual(historical.execution_seconds(),25)
            self.assertEqual(historical.pointer(),json.loads(parent.pointer_path.read_bytes()))
            for operation in (lambda:historical.append({}),historical.begin_execution,historical.budget,
                              lambda:historical.request('POST','/api/games',{})):
                with self.assertRaises(ValueError):operation()
            child=CampaignRecorder.create_protocol_continuation(self.root/'v2/run',PROFILE,parent.base,self.binding())
            self.assertEqual(child.execution_seconds(),25)
            self.assertEqual(child.manifest['lineage']['creations'],1)
            self.controller.write_text('changed active candidate')
            CampaignRecorder.sealed_protocol_parent(seal)
            with self.assertRaisesRegex(ValueError,'Frozen campaign file changed'):CampaignRecorder(child.folder)
        self.assertEqual({p:p.read_bytes() for p in before},before)

    def test_browser_continuation_checks_clock_before_importing_parent(self):
        from analysis.browser_campaign_bridge import BrowserCampaignBridge, create_browser_run
        from io import BytesIO
        import threading, urllib.error, urllib.request
        real_urlopen=urllib.request.urlopen
        parent,_=self.archived_parent()
        executable=self.root/'CASTLE1.EXE';executable.write_bytes(b'original executable')
        assembly=self.root/'bin/Release/net10.0/CastleOfTheWinds.dll'
        assembly.parent.mkdir(parents=True);assembly.write_bytes(b'managed executable')
        digest=lambda path:hashlib.sha256(path.read_bytes()).hexdigest()
        self.protocol['controller']['files'][str(assembly.relative_to(self.root))]=digest(assembly)
        self.protocol['controller']['externalFiles']={str(executable):digest(executable)};self.write_board()
        host=dict(assemblyPath=str(assembly),episode1Path=str(executable),episode1Sha256=digest(executable))
        def clock_response(value):return BytesIO(json.dumps(value).encode())
        with patch('analysis.record_public_campaign.__file__',str(self.root/'analysis/record_public_campaign.py')), \
             patch('analysis.browser_campaign_bridge.urllib.request.urlopen',side_effect=lambda *a,**k:clock_response(host)), \
             patch('analysis.browser_campaign_bridge.native_comparison_clock_matches',return_value=False):
            with self.assertRaisesRegex(RuntimeError,'server clock'):
                create_browser_run(self.root/'v2/run',parent.base,self.board,'A/D0')
            self.assertFalse((self.root/'v2/run').exists())
        with patch('analysis.record_public_campaign.__file__',str(self.root/'analysis/record_public_campaign.py')), \
             patch('analysis.browser_campaign_bridge.urllib.request.urlopen',side_effect=lambda *a,**k:clock_response(dict(host,episode1Sha256='wrong'))), \
             patch('analysis.browser_campaign_bridge.native_comparison_clock_matches',return_value=True):
            with self.assertRaisesRegex(RuntimeError,'identities'):
                create_browser_run(self.root/'v2/run',parent.base,self.board,'A/D0')
            self.assertFalse((self.root/'v2/run').exists())
        with patch('analysis.record_public_campaign.__file__',str(self.root/'analysis/record_public_campaign.py')), \
             patch('analysis.browser_campaign_bridge.urllib.request.urlopen',side_effect=lambda *a,**k:clock_response(dict(host,assemblyPath=str(self.root/'other.dll')))), \
             patch('analysis.browser_campaign_bridge.native_comparison_clock_matches',return_value=True):
            with self.assertRaisesRegex(RuntimeError,'identities'):
                create_browser_run(self.root/'v2/run',parent.base,self.board,'A/D0')
            self.assertFalse((self.root/'v2/run').exists())
        with patch('analysis.record_public_campaign.__file__',str(self.root/'analysis/record_public_campaign.py')), \
             patch('analysis.browser_campaign_bridge.urllib.request.urlopen',side_effect=lambda *a,**k:clock_response(host)), \
             patch('analysis.browser_campaign_bridge.native_comparison_clock_matches',return_value=True):
            child=create_browser_run(self.root/'v2/run',parent.base,self.board,'A/D0')
            self.assertEqual(child.manifest['lineage']['creations'],1)
            self.assertEqual(child.manifest['lineage']['previousBudgetIntents'],2)
            self.assertEqual(child.manifest['lineage']['previousReloads'],0)
            self.assertEqual([event['kind'] for event in child.events()],['parent-import'])
            self.assertEqual((child.folder/'saves'/child.pointer()['save']).read_bytes(),b'unit-test-native-save')
            server=BrowserCampaignBridge(child)
            thread=threading.Thread(target=server.serve_forever,daemon=True);thread.start()
            base='http://127.0.0.1:'+str(server.server_port)
            try:
                response=json.dumps(dict(id='loaded-character',state=dict(area=2))).encode()
                with patch.object(child,'request',return_value=(200,response)) as request:
                    load=urllib.request.Request(base+'/api/games/load',data=b'unit-test-native-save',
                                                headers={'Content-Type':'application/octet-stream'})
                    with real_urlopen(load) as result:self.assertEqual(json.load(result)['id'],'loaded-character')
                    self.assertEqual(request.call_args.args[:2],('POST','/api/games/load'))
                kinds=[event['kind'] for event in child.events()]
                self.assertEqual(kinds.count('reload-intent'),1)
                self.assertEqual(child.manifest['lineage']['previousReloads']+kinds.count('reload-intent'),1)
                create=urllib.request.Request(base+'/api/games',data=json.dumps({k:PROFILE[k] for k in
                    ('attributes','female','startingSpell','difficulty')}).encode())
                with self.assertRaises(urllib.error.HTTPError) as error:real_urlopen(create)
                self.assertEqual(error.exception.code,409)
                error.exception.close()
                self.assertNotIn('create-intent',[event['kind'] for event in child.events()])
            finally:
                server.shutdown();thread.join();server.server_close()

    def test_archived_continuation_requires_bound_amendment_and_preserves_limits_case_and_profile(self):
        parent,seal=self.archived_parent()
        with patch('analysis.record_public_campaign.__file__',str(self.root/'analysis/record_public_campaign.py')):
            frozen=self.binding()
            changes=(dict(amendment={}),dict(amendment='invalid'),dict(amendment=dict(frozen['amendment'],parentReportSha256='0'*64)),
                     dict(caseId='A/D1'),dict(budgets=dict(frozen['budgets'],loads=41)))
            for change in changes:
                with self.subTest(change=change),self.assertRaises(ValueError):
                    CampaignRecorder.create_protocol_continuation(self.root/'v2/run',PROFILE,parent.base,dict(frozen,**change))
                self.assertFalse((self.root/'v2/run').exists())
            with self.assertRaisesRegex(ValueError,'profile differs'):
                CampaignRecorder.create_protocol_continuation(self.root/'v2/run',dict(PROFILE,female=True),parent.base,frozen)

    def test_archived_parent_rejects_seal_or_archive_tampering(self):
        parent,seal=self.archived_parent()
        with patch('analysis.record_public_campaign.__file__',str(self.root/'analysis/record_public_campaign.py')):
            for key in ('sha256','manifestSha256','journalSha256','checkpointSha256','protocolSpecSha256'):
                with self.subTest(key=key),self.assertRaises(ValueError):
                    CampaignRecorder.sealed_protocol_parent(dict(seal,**{key:'0'*64}))
            (Path(seal['archiveRoot'])/'analysis/controller.py').write_text('tampered archive')
            with self.assertRaisesRegex(ValueError,'Archived'):CampaignRecorder.sealed_protocol_parent(seal)

    def test_archived_parent_maps_external_frozen_files_without_weakening_hashes(self):
        parent,seal=self.archived_parent()
        manifest_path=parent.folder/'manifest.json';manifest=json.loads(manifest_path.read_text())
        frozen=manifest['campaignProtocol'];original=next(iter(frozen['files']))
        external='/other-worktree/original.exe';payload=b'original game executable'
        frozen['files'][external]=hashlib.sha256(payload).hexdigest()
        manifest_path.write_text(json.dumps(manifest));seal['manifestSha256']=hashlib.sha256(manifest_path.read_bytes()).hexdigest()
        report=Path(seal['report']);doc=json.loads(report.read_text())
        doc.update(campaignProtocol=frozen,manifestSha256=seal['manifestSha256'])
        report.write_text(json.dumps(doc));seal['sha256']=hashlib.sha256(report.read_bytes()).hexdigest()
        archive=Path(seal['archiveRoot']);(archive/'external.exe').write_bytes(payload)
        seal['archiveFiles']={original:'analysis/controller.py',external:'external.exe'}
        with patch('analysis.record_public_campaign.__file__',str(self.root/'analysis/record_public_campaign.py')):
            self.assertEqual(CampaignRecorder.sealed_protocol_parent(seal)['lineage']['creations'],1)
            for mapping in ({original:'analysis/controller.py'},dict(seal['archiveFiles'],**{external:'../outside'}),
                            dict(seal['archiveFiles'],**{external:str(archive/'external.exe')})):
                with self.subTest(mapping=mapping),self.assertRaises(ValueError):
                    CampaignRecorder.sealed_protocol_parent(dict(seal,archiveFiles=mapping))
            (archive/'external.exe').write_bytes(b'tampered')
            with self.assertRaisesRegex(ValueError,'Archived'):
                CampaignRecorder.sealed_protocol_parent(seal)

    def test_exact_null_registry_repair_preserves_both_sealed_ancestors(self):
        original,v1seal=self.sealed_parent()
        self.protocol['id']='episode-1-five-day-acceptance-v2'
        self.protocol['sourceCommit']='a'*40
        files=[self.controller]
        for index in range(5):
            file=self.root/f'analysis/helper{index}.py';file.write_text(f'old helper {index}');files.append(file)
        dll=self.root/'bin/Release/net10.0/CastleOfTheWinds.dll';dll.parent.mkdir(parents=True);dll.write_bytes(b'old dll');files.append(dll)
        originals={str(file.relative_to(self.root)):file.read_bytes() for file in files}
        self.protocol['controller']['files']={name:hashlib.sha256(raw).hexdigest() for name,raw in originals.items()}
        self.write_board()
        frozen=campaign_protocol_binding(self.board,'A/D0',files)
        with patch('analysis.record_public_campaign.__file__',str(self.root/'analysis/record_public_campaign.py')):
            failed=CampaignRecorder.create_protocol_continuation(self.root/'v2/run',PROFILE,original.base,frozen)
            with patch.object(failed,'request',return_value=(200,json.dumps(dict(id='same',state=dict(area=2))).encode())):failed.reload()
            failed.append(dict(kind='execution-start',at=200));failed.append(dict(kind='execution-stop',at=201))
            report=failed.folder.parent/'final-report.json'
            report.write_text(json.dumps(dict(result='subprocess-failed',winner=False,checkpoint=failed.pointer(),campaignProtocol=frozen,
                manifestSha256=hashlib.sha256((failed.folder/'manifest.json').read_bytes()).hexdigest(),
                journalSHA256=hashlib.sha256(failed.journal_path.read_bytes()).hexdigest())))
            oldboard=self.root/'frozen-v2.json';oldboard.write_bytes(self.board.read_bytes())
            log=self.root/'failure.log';log.write_text('ValueError: Missing or truncated creature registry.')
            seal=dict(kind='null-registry-harness-repair',report=str(report),sha256=hashlib.sha256(report.read_bytes()).hexdigest(),
                manifestSha256=hashlib.sha256((failed.folder/'manifest.json').read_bytes()).hexdigest(),
                journalSha256=hashlib.sha256(failed.journal_path.read_bytes()).hexdigest(),checkpointSha256=failed.pointer()['sha256'],
                protocolSpecSha256=frozen['protocolSpecSha256'],archiveRoot=v1seal['archiveRoot'],sourceCommit='a'*40,
                frozenBoard=dict(path=str(oldboard),sha256=hashlib.sha256(oldboard.read_bytes()).hexdigest()),
                failureLog=dict(path=str(log),sha256=hashlib.sha256(log.read_bytes()).hexdigest()),
                historicalBinary=dict(path=str(dll.relative_to(self.root)),sha256=hashlib.sha256(b'old dll').hexdigest(),archiveAvailable=False))
            self.controller.write_text('repaired recorder');dll.write_bytes(b'new tested dll')
            receiving=dict(frozen,protocolId='episode-1-five-day-acceptance-v2-harness-repair',
                continuationParent=seal,runDirectory=str(self.root/'repair/run'),
                files={str(file):hashlib.sha256(file.read_bytes()).hexdigest() for file in files})
            def git_show(args,**kwargs):return originals[args[-1].split('CastleOfTheWinds/',1)[1]]
            before=(failed.folder/'manifest.json').read_bytes(),failed.journal_path.read_bytes()
            with patch('analysis.record_public_campaign.subprocess.check_output',side_effect=git_show):
                with self.assertRaisesRegex(ValueError,'changed'):CampaignRecorder(failed.folder)
                repair=CampaignRecorder.create_protocol_continuation(self.root/'repair/run',PROFILE,failed.base,receiving)
                self.assertEqual(repair.manifest['lineage']['previousBudgetIntents'],3)
                self.assertEqual(repair.manifest['lineage']['previousReloads'],1)
                self.assertEqual(repair.execution_seconds(),26)
                self.assertEqual(repair.manifest['lineage']['creations'],1)
                CampaignRecorder(repair.folder)
                self.assertEqual((failed.folder/'manifest.json').read_bytes(),before[0]);self.assertEqual(failed.journal_path.read_bytes(),before[1])
                with self.assertRaisesRegex(ValueError,'already exists'):
                    CampaignRecorder.create_protocol_continuation(self.root/'repair/run',PROFILE,failed.base,receiving)
                for change in (dict(policySha256='0'*64),dict(phaseDeadlineUtc='2031-01-01T00:00:00Z')):
                    with self.assertRaises(ValueError):
                        CampaignRecorder.create_protocol_continuation(self.root/'repair/run',PROFILE,failed.base,dict(receiving,**change))
                failed.journal_path.write_bytes(before[1]+json.dumps(dict(kind='command-intent',at=300)).encode()+b'\n')
                changed_report=json.loads(report.read_text());changed_report['journalSHA256']=hashlib.sha256(failed.journal_path.read_bytes()).hexdigest()
                report_bytes=report.read_bytes();report.write_text(json.dumps(changed_report))
                changed_seal=dict(seal,sha256=hashlib.sha256(report.read_bytes()).hexdigest(),journalSha256=changed_report['journalSHA256'])
                with self.assertRaisesRegex(ValueError,'gameplay or repeated'):
                    CampaignRecorder.sealed_protocol_parent(changed_seal)
                failed.journal_path.write_bytes(before[1]);report.write_bytes(report_bytes)
                log.write_text('different failure')
                with self.assertRaisesRegex(ValueError,'failure evidence'):CampaignRecorder(repair.folder)

    def test_mutable_result_ignored_but_spec_change_bound(self):
        before=self.binding();self.protocol['cases'][0].update(status='running',recordedIntents=12);self.write_board()
        self.assertEqual(before,self.binding())
        self.protocol['profiles'][0]['attributes'][0]=71;self.write_board()
        self.assertNotEqual(before['protocolSpecSha256'],self.binding()['protocolSpecSha256'])
    def test_stage_and_unfrozen_controller_refuse(self):
        with self.assertRaisesRegex(ValueError,'Prior case'):self.binding('A/D1')
        self.protocol['controller']['sha256']=None;self.write_board()
        with self.assertRaisesRegex(ValueError,'frozen'):self.binding()
    def test_file_change_and_changed_binding_refuse(self):
        recorder=self.recorder()
        with self.assertRaisesRegex(ValueError,'differs'):recorder.verify_protocol(dict(self.binding(),caseId='A/D1'))
        self.controller.write_text('changed')
        with self.assertRaisesRegex(ValueError,'changed'):CampaignRecorder(recorder.folder)

    def test_frozen_external_executable_is_checked_on_bind_and_resume(self):
        with tempfile.TemporaryDirectory() as directory:
            executable=Path(directory)/'CASTLE1.EXE';executable.write_bytes(b'original executable')
            self.protocol['controller']['externalFiles']={str(executable):hashlib.sha256(executable.read_bytes()).hexdigest()}
            self.write_board();recorder=self.recorder()
            self.assertIn(str(executable),recorder.manifest['campaignProtocol']['files'])
            executable.write_bytes(b'changed executable')
            with self.assertRaisesRegex(ValueError,'external file changed'):self.binding()
            with self.assertRaisesRegex(ValueError,'Frozen campaign file changed'):CampaignRecorder(recorder.folder)
            self.protocol['controller']['externalFiles']={'relative.exe':'0'*64};self.write_board()
            with self.assertRaisesRegex(ValueError,'canonical'):self.binding()
    def test_active_intervals_exclude_downtime_and_preserve_total(self):
        with patch('analysis.record_public_campaign.time.time',return_value=100):
            recorder=self.recorder();recorder.begin_execution()
        with patch('analysis.record_public_campaign.time.time',return_value=125):recorder.end_execution()
        with patch('analysis.record_public_campaign.time.time',return_value=10000):
            resumed=CampaignRecorder(recorder.folder);self.assertEqual(resumed.execution_seconds(),25);resumed.begin_execution()
        with patch('analysis.record_public_campaign.time.time',return_value=10015):
            self.assertEqual(resumed.execution_seconds(),40);resumed.end_execution()
        with patch('analysis.record_public_campaign.time.time',return_value=99999):self.assertEqual(resumed.execution_seconds(),40)
    def test_unfinalized_execution_and_cap_refuse(self):
        with patch('analysis.record_public_campaign.time.time',return_value=100):
            recorder=self.recorder();recorder.begin_execution()
        with patch('analysis.record_public_campaign.time.time',return_value=101):
            with self.assertRaisesRegex(RuntimeError,'already owned'):CampaignRecorder(recorder.folder).begin_execution()
            import os
            os.close(recorder._execution_lease);recorder._execution_lease=None
            with self.assertRaisesRegex(RuntimeError,'not finalized'):CampaignRecorder(recorder.folder).begin_execution()
        with patch('analysis.record_public_campaign.time.time',return_value=14500):
            with self.assertRaisesRegex(RuntimeError,'budget exhausted'):recorder.budget()
    def test_legacy_wall_clock_unchanged(self):
        with patch('analysis.record_public_campaign.time.time',return_value=100):
            recorder=CampaignRecorder.create(self.root/'legacy',dict(PROFILE,maxSeconds=10),'http://127.0.0.1:1')
        with patch('analysis.record_public_campaign.time.time',return_value=111):
            with self.assertRaisesRegex(RuntimeError,'elapsed-time'):recorder.budget()
    def test_stage_requires_hashed_ending_and_fresh_process_evidence(self):
        report=self.root/'final.json';(self.root/'artifacts').mkdir()
        digest=hashlib.sha256(b'actual-save').hexdigest()
        for name in ('pre-ending.sav','ending.sav'):(self.root/'artifacts'/name).write_bytes(b'actual-save')
        proof=self.root/'persistence-proof.log'
        proof.write_text(json.dumps(dict(freshProcessMatched=True,page=15,saveRoundTrip=True,winnerText='A Total Winner',preEndingSaveSha256=digest,
            endingPhase='save',saveStreamBytes=11,saveStreamSha256=digest,recordedEndingLoaded=True,fixedClock=PROFILE['fixedClock'])))
        value=dict(result='completed',winner=True,freshProcessPersistence=True,campaignProtocol=dict(caseId='A/D0',protocolSpecSha256=self.binding()['protocolSpecSha256']),
            endingArtifacts={name:dict(bytes=11,sha256=digest) for name in ('pre-ending.sav','ending.sav')},
            persistenceProof=dict(path=str(proof),sha256=hashlib.sha256(proof.read_bytes()).hexdigest()))
        report.write_text(json.dumps(value))
        self.protocol['cases'][0]['result']=dict(report=str(report),sha256=hashlib.sha256(report.read_bytes()).hexdigest());self.write_board()
        self.assertEqual(self.binding('A/D1')['difficulty'],1)
        (self.root/'artifacts/ending.sav').write_bytes(b'tampered')
        with self.assertRaisesRegex(ValueError,'artifact changed'):self.binding('A/D1')
        (self.root/'artifacts/ending.sav').write_bytes(b'actual-save')
        good = json.loads(proof.read_text())
        for field, wrong in [('saveStreamSha256','wrong'), ('saveStreamBytes',12), ('winnerText','other'),
                             ('fixedClock','wrong'), ('recordedEndingLoaded',False), ('endingPhase','cancel')]:
            with self.subTest(field=field):
                proof.write_text(json.dumps(good | {field:wrong}))
                value['persistenceProof']['sha256']=hashlib.sha256(proof.read_bytes()).hexdigest()
                report.write_text(json.dumps(value))
                self.protocol['cases'][0]['result']['sha256']=hashlib.sha256(report.read_bytes()).hexdigest()
                self.write_board()
                with self.assertRaisesRegex(ValueError,'ending replay proof'):self.binding('A/D1')
        proof.write_text('tampered')
        with self.assertRaisesRegex(ValueError,'evidence changed'):self.binding('A/D1')
    def test_protocol_profile_and_amendment_refuse_and_stop_is_idempotent(self):
        with self.assertRaisesRegex(ValueError,'Profile differs'):
            CampaignRecorder.create(self.root/'run',dict(PROFILE,female=True),'http://127.0.0.1:1',protocol=self.binding())
        recorder=self.recorder();recorder.begin_execution();recorder.end_execution();recorder.end_execution()
        self.assertEqual(sum(x['kind']=='execution-stop' for x in recorder.events()),1)
        for method,args in ((recorder.continue_window,(10,)),(recorder.revise_procedure,(10,'not allowed change')),(recorder.increase_command_budget,(20001,))):
            with self.assertRaisesRegex(RuntimeError,'cannot be amended'):method(*args)
    def test_run_alias_cannot_create_second_case(self):
        with self.assertRaisesRegex(ValueError,'Run directory differs'):
            CampaignRecorder.create(self.root/'second',PROFILE,'http://127.0.0.1:1',protocol=self.binding())
        self.assertFalse((self.root/'second').exists())
    def test_b_profile_stays_declared_but_not_enabled(self):
        self.protocol['profiles'].append(dict(self.protocol['profiles'][0],id='B',female=True,attributes=[60,60,60,50],localDateTime='1993-08-08T14:22:09Z'))
        self.protocol['cases'].append(dict(id='B/D0',profileId='B',difficulty=0,stage='hold',runDirectory=str(self.root/'B/run')))
        self.write_board()
        with self.assertRaisesRegex(ValueError,'approved execution order'):self.binding('B/D0')
    def test_controller_resume_timeout_excludes_downtime(self):
        from analysis.accept_episode_one_ending import controller_remaining_seconds
        with patch('analysis.record_public_campaign.time.time',return_value=100):
            recorder=self.recorder();recorder.begin_execution()
        with patch('analysis.record_public_campaign.time.time',return_value=130):recorder.end_execution()
        with patch('analysis.record_public_campaign.time.time',return_value=100000):
            recorder.begin_execution()
            with patch('analysis.accept_episode_one_ending.time.monotonic',return_value=500):
                self.assertEqual(controller_remaining_seconds(recorder,14400,500),14370)
        with patch('analysis.record_public_campaign.time.time',return_value=100010):
            with patch('analysis.accept_episode_one_ending.time.monotonic',return_value=510):
                self.assertEqual(controller_remaining_seconds(recorder,14400,500),14360)
    def test_same_controller_other_helper_change_refuses_new_case(self):
        self.controller.write_text('changed helper')
        self.protocol['controller']['sha256']=hashlib.sha256(self.controller.read_bytes()).hexdigest()
        self.write_board()
        with self.assertRaisesRegex(ValueError,'candidate changed'):self.binding()
    def test_report_finalization_keeps_lease_and_charges_elapsed_proof_time(self):
        from analysis import accept_episode_one_ending as ending
        import contextlib,io
        with patch('analysis.record_public_campaign.time.time',return_value=100):
            recorder=self.recorder();recorder.begin_execution()
        writes=[];original=Path.write_text
        def observed_write(path,*args,**kwargs):
            if path.name=='final-report.json':
                with self.assertRaisesRegex(RuntimeError,'already owned'):
                    CampaignRecorder(recorder.folder).begin_execution()
                writes.append(recorder.execution_seconds())
            return original(path,*args,**kwargs)
        procedure=dict(logPath=str(self.root/'acceptance.jsonl'),artifactRoot=str(self.root/'artifacts'))
        with patch.object(ending,'ACTIVE_RECORDER',recorder),patch.object(ending,'FINAL_OBSERVATION',dict(state={})),patch.object(ending,'ACCEPTANCE_PROCEDURE',procedure),patch('analysis.record_public_campaign.time.time',return_value=150),patch.object(Path,'write_text',observed_write),contextlib.redirect_stdout(io.StringIO()):
            self.assertEqual(ending.report_result(0,14400,1,'stopped'),1)
        self.assertEqual(writes,[50,50]);self.assertIsNone(recorder._execution_lease)
        report=json.loads((self.root/'final-report.json').read_text())
        self.assertEqual(report['cumulativeExecutionSeconds'],50)
        self.assertEqual(report['journalSHA256'],hashlib.sha256(recorder.journal_path.read_bytes()).hexdigest())
        # The host's normal finally must not close the interval before persistence starts.
        source=Path(ending.__file__).read_text();host_finally=source[source.index('    finally:\n        if recorder and FINAL_OBSERVATION'):source.index("    gate = subprocess.run",source.index('def main():'))]
        self.assertNotIn('end_execution',host_finally)
    def test_ambient_tactic_override_refuses_every_case(self):
        import os
        with patch.dict(os.environ,{'COTW_PRECAST_PHASE_DOOR_LEVEL3':'1'}):
            with self.assertRaisesRegex(ValueError,'Ambient controller environment'):self.binding()
        expected=self.binding()
        self.protocol['controller']['environment']={'TZ':'UTC'};self.write_board()
        with patch.dict(os.environ,{'TZ':'UTC'}):
            self.assertNotEqual(expected['protocolSpecSha256'],self.binding()['protocolSpecSha256'])
        with self.assertRaisesRegex(ValueError,'Ambient controller environment'):self.binding()
    def test_protocol_resume_derives_paths_before_legacy_required_flags(self):
        from analysis import accept_episode_one_ending as ending
        import sys
        frozen=self.binding();frozen['profile']=dict(frozen['profile'],localDateTime=PROFILE['fixedClock'])
        def checked_slot(log,*args,**kwargs):
            self.assertEqual(log,self.root/'acceptance.jsonl')
            self.assertEqual(args[-1],0)
            raise RuntimeError('derived frozen paths reached')
        argv=['accept_episode_one_ending.py','--protocol-board',str(self.board),'--case-id','A/D0','--run',str(self.root/'run'),'--resume']
        with patch('analysis.record_public_campaign.campaign_protocol_binding',return_value=frozen),patch.object(ending,'validate_attempt_slot',side_effect=checked_slot),patch.object(ending,'start_server') as server,patch.object(sys,'argv',argv):
            with self.assertRaisesRegex(RuntimeError,'derived frozen paths reached'):ending.main()
        server.assert_not_called()
    def test_phase_cutoff_rejects_start_resume_and_command(self):
        from analysis.record_public_campaign import protocol_deadline
        from analysis.accept_episode_one_ending import controller_remaining_seconds
        cutoff=protocol_deadline(self.protocol)
        with patch('analysis.record_public_campaign.time.time',return_value=cutoff-10):
            recorder=self.recorder();recorder.begin_execution()
            with patch('analysis.accept_episode_one_ending.time.monotonic',return_value=500):
                self.assertEqual(controller_remaining_seconds(recorder,14400,500),10)
        with patch('analysis.record_public_campaign.time.time',return_value=cutoff):
            with self.assertRaisesRegex(ValueError,'phase deadline'):self.binding()
            with patch.object(recorder,'pointer',return_value={'sessionId':'unit-only'}):
                with self.assertRaisesRegex(RuntimeError,'phase deadline'):recorder.command('/move',{'action':1})
            recorder.end_execution()
            with self.assertRaisesRegex(RuntimeError,'phase deadline'):CampaignRecorder(recorder.folder).begin_execution()
