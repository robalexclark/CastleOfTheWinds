"""Check rollback before selling starter gear."""
import unittest
from test_town_recovery_integration import actual

class EarlyEquipmentTest(unittest.TestCase):
    def test_funded_purchase_and_unfunded_or_unexpected_quote_rollback(self):
        for funds,offer in ((0,100),(0,2400),(-100,1200),(79,1200)):
            with self.subTest(funds=funds,offer=offer):
                state=dict(area=0,level=2,health=16,maximumHealth=16,spells=[],wallet=funds,bank=0,bag=[],equipment=[dict(slot=5,handle=1,name='Enchanted Small Wooden Shield',canRemove=True),dict(slot=2,handle=2,name='Normal Hammer',canRemove=True)],merchant=dict(type=0,stock=[dict(handle=3,name='Normal Small Wooden Shield',price=525),dict(handle=4,name='Normal Spear',price=840)]))
                def transfer(path,payload):
                    source,destination=('equipment','bag') if payload['destination']=='bag' else ('bag','equipment')
                    item=next(i for i in state[source] if i['handle']==payload['handle']);state[source].remove(item)
                    item.update(canSell=True,price=offer if item['handle']==1 else 240)
                    if 'slot' in payload:item['slot']=payload['slot']
                    state[destination].append(item)
                    return state
                funded=funds==79 and offer==1200
                sales=[];purchases=[];comparisons=[]
                def sell(prefix,handle):
                    self.assertTrue(funded)
                    item=next(i for i in state['bag'] if i['handle']==handle)
                    state['wallet']+=item['price'];state['bag'].remove(item);sales.append(handle)
                    return state
                def request(path,payload):
                    self.assertTrue(funded)
                    if path.endswith('/buy'):
                        item=next(i for i in state['merchant']['stock'] if i['handle']==payload['handle'])
                        purchases.append(item);state['purchase']={'text':'original quote'}
                    else:
                        item=purchases[-1];state['wallet']-=item['price'];state['bag'].append(dict(item));state['message']=''
                    return state
                def compare(operation,inputs,before,**kwargs):
                    self.assertEqual('fixed',inputs['localDateTime']);self.assertEqual('original quote',kwargs['purchase_prompt']);comparisons.append(operation)
                shop=actual('prepare_early_melee_equipment',http_request=lambda path:dict(state=dict(records={'2':'05','4':'08'})),has_timed_effect=lambda *args:False,normal_weapon_damage_score=lambda raw:raw[0],transfer_item_and_compare=transfer,sell_carried_item=sell,request=request,compare_public_step=compare,test_now='fixed')
                result,bought=shop('/games/test',state)
                self.assertEqual([],result['bag'])
                if funded:
                    self.assertEqual([1,2],sales);self.assertEqual([3,4],[i['handle'] for i in purchases])
                    self.assertEqual(['merchant-buy','merchant-buy'],comparisons)
                    self.assertEqual(154,result['wallet']);self.assertEqual(2,len(bought))
                    self.assertEqual({3,4},{i['handle'] for i in result['equipment']})
                else:
                    self.assertEqual([],bought);self.assertEqual([],sales);self.assertEqual([],purchases)
                    self.assertEqual({1,2},{i['handle'] for i in result['equipment']})
