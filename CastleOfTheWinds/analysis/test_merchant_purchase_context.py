"""Logical purchase caller projections; no native captures or game mutations."""
import copy
import struct
import unittest
from campaign_route_rules import merchant_buy_context, merchant_buy_after_context, merchant_buy_public_messages, apply_inventory_transfer_context


class MerchantPurchaseContextTest(unittest.TestCase):
    def state(self, selected=1, quantity=False):
        data=bytearray(65536);data[0x4eb6]=2
        for offset,value in ((0x5ae,4),(0x4dea,100),(0x52e+4*14,200),(0x4156,7)):
            struct.pack_into('<H',data,offset,value)
        player=bytearray(113);struct.pack_into('<H',player,108,300)
        stock=bytearray(55);stock[9]=128;struct.pack_into('<HH',stock,36,3,3)
        for i,handle in enumerate((401,400,402)):struct.pack_into('<H',stock,43+i*5,handle)
        item=bytearray(22);item[0]=8;item[9]=1|(8 if quantity else 0)
        records={'100':player.hex(),'200':stock.hex(),'300':bytes(43).hex()}
        records.update({str(handle):item.hex() for handle in (400,401,402)})
        return dict(data=data.hex(),records=records),dict(handle=(401,400,402)[selected],proceed=True)

    def receipt(self, context, count):
        return dict(Handle=context['handle'],Destination='bag',ReachedUiTail=True,
                    SourceOwner=200,SourceCount=count,FromHand=False,TargetIsIcon=False)

    def test_before_uses_actual_stock_and_bag_without_mutating_snapshot(self):
        state,inputs=self.state();original=copy.deepcopy(state)
        context=merchant_buy_context(state,inputs);prepared=bytes.fromhex(apply_inventory_transfer_context(state,context['before'])['data'])
        self.assertEqual(state,original)
        self.assertEqual(struct.unpack_from('<HH',prepared,0x4b6d),(1,200))
        self.assertEqual(struct.unpack_from('<HH',prepared,0x4b7e),(65535,300))
        self.assertEqual(struct.unpack_from('<H',prepared,0x4cbc)[0],2)

    def test_after_uses_pre_scheduler_count_including_restored_and_last_rows(self):
        for index,count,expected in ((1,2,1),(2,2,1),(2,3,2),(1,0,65535),(1,32768,0)):
            with self.subTest(index=index,count=count):
                state,inputs=self.state(index);context=merchant_buy_context(state,inputs)
                after=merchant_buy_after_context(context,self.receipt(context,count))
                self.assertEqual(struct.unpack_from('<H',after[0x4b60],13)[0],expected)
                self.assertEqual(struct.unpack_from('<H',after[0x4b60],30)[0],0)
                self.assertEqual(after[0x4914],b'\x01\x00')
                self.assertEqual(after[0x4156],b'\x07\x00')
                self.assertEqual(after[0x1c6]+after[0x1c8],b'\xff'*4)

    def test_no_tail_retains_source_selection_and_unselected_bag(self):
        state,inputs=self.state();context=merchant_buy_context(state,dict(inputs,proceed=False))
        after=merchant_buy_after_context(context,None)
        self.assertEqual(after[0x4b60],context['before'][0x4b60])
        self.assertEqual(after[0x4914],bytes(2))
        with self.assertRaises(ValueError):merchant_buy_after_context(context,self.receipt(context,2))

    def test_refuses_wrong_ownership_decision_and_missing_quantity_input(self):
        state,inputs=self.state()
        for changes in (dict(handle=999),dict(proceed=1)):
            with self.subTest(changes=changes),self.assertRaises(ValueError):merchant_buy_context(state,inputs|changes)
        data=bytearray.fromhex(state['data']);struct.pack_into('<H',data,0x5ae,3)
        with self.assertRaises(ValueError):merchant_buy_context(dict(state,data=data.hex()),inputs)
        state,inputs=self.state(quantity=True)
        with self.assertRaises(ValueError):merchant_buy_context(state,inputs)
        merchant_buy_context(state,inputs|dict(quantityText='1'))

    def test_rejects_receipt_changes_instead_of_using_final_inventory_count(self):
        state,inputs=self.state();context=merchant_buy_context(state,inputs);receipt=self.receipt(context,2)
        for change in (dict(Handle=999),dict(SourceOwner=300),dict(Destination='hand'),
                       dict(FromHand=True),dict(TargetIsIcon=True),dict(SourceCount=True)):
            with self.subTest(change=change),self.assertRaises(ValueError):merchant_buy_after_context(context,receipt|change)

    def test_price_dialog_is_checked_separately_from_gameplay_messages(self):
        prompt="It'll cost you 525 C.P. for that. Take it?"
        dialog=dict(pending=False,answered=True,text=prompt,price=525,reachedUiTail=True,sourceCount=2,wholeCallerCompleted=True)
        native=dict(purchaseDialog=dialog,messages=[prompt,'inventory warning'])
        managed=copy.deepcopy(native)
        self.assertEqual(merchant_buy_public_messages(native,managed,prompt),['inventory warning'])
        with self.assertRaises(AssertionError):merchant_buy_public_messages(native,managed,'wrong price')
        changed=copy.deepcopy(managed);changed['purchaseDialog']['sourceCount']=3
        with self.assertRaises(AssertionError):merchant_buy_public_messages(native,changed,prompt)
        changed=copy.deepcopy(native);changed['messages'].reverse()
        with self.assertRaises(AssertionError):merchant_buy_public_messages(changed,managed,prompt)


if __name__=='__main__':unittest.main()
