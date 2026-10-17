// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1068:0326; signature and types are provisional.
// Calls: [FUN_1060_0000, FUN_1048_00ca, FUN_1078_0808]
// Callers: [FUN_1068_179a, FUN_1058_18f6, FUN_1068_0162]

undefined2 __stdcall16far
FUN_1068_0326(uint param_1,int param_2,uint param_3,int param_4,int *param_5)

{
  int iVar1;
  uint uVar2;
  int unaff_BP;
  uint uVar3;
  bool bVar4;
  undefined1 auStack_107 [257];
  int *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  do {
    iVar1 = *param_5;
    bVar4 = param_5 == DAT_10f8_4dea;
    if (bVar4) {
      uVar2 = *(int *)(iVar1 + 0x16) << 1 | (uint)(*(int *)(iVar1 + 0x14) < 0);
      uVar3 = *(int *)(iVar1 + 0xe) + param_4 + (uint)CARRY2(*(uint *)(iVar1 + 0xc),param_3);
      if ((uVar3 <= uVar2) &&
         ((uVar3 < uVar2 || (*(uint *)(iVar1 + 0xc) + param_3 <= (uint)(*(int *)(iVar1 + 0x14) * 2))
          ))) goto LAB_1068_037a;
LAB_1068_0426:
      if ((DAT_10f8_4eb7 & 0x80) != 0) {
        return 0;
      }
      iVar1 = (-(uint)!bVar4 & 0xff7b) + 0x343;
LAB_1068_03f1:
      local_6 = param_5;
      iVar1 = FUN_1060_0000(auStack_107 + 1,iVar1);
      if (!bVar4) {
        FUN_1078_0808(0,0,auStack_107 + iVar1,local_6);
      }
      FUN_1048_00ca(1,auStack_107 + 1);
      return 0;
    }
LAB_1068_037a:
    if (!bVar4) {
      uVar2 = *(int *)(iVar1 + 0xe) + param_4 + (uint)CARRY2(*(uint *)(iVar1 + 0xc),param_3);
      if ((*(uint *)(iVar1 + 0x16) < uVar2) ||
         ((*(uint *)(iVar1 + 0x16) <= uVar2 &&
          (*(uint *)(iVar1 + 0x14) < *(uint *)(iVar1 + 0xc) + param_3)))) goto LAB_1068_0426;
    }
    uVar2 = *(int *)(iVar1 + 0x12) + param_2 + (uint)CARRY2(*(uint *)(iVar1 + 0x10),param_1);
    if ((*(uint *)(iVar1 + 0x1a) < uVar2) ||
       ((*(uint *)(iVar1 + 0x1a) <= uVar2 &&
        (*(uint *)(iVar1 + 0x18) < *(uint *)(iVar1 + 0x10) + param_1)))) {
      if ((DAT_10f8_4eb7 & 0x80) != 0) {
        return 0;
      }
      iVar1 = (-(uint)!bVar4 & 0xff79) + 0x344;
      goto LAB_1068_03f1;
    }
    if ((*(byte *)(iVar1 + 9) & 0x20) != 0) {
      param_2 = 0;
      param_1 = 0;
    }
    if ((*(byte *)(iVar1 + 9) & 0x10) != 0) {
      param_4 = 0;
      param_3 = 0;
    }
    param_5 = (int *)*(undefined2 *)(iVar1 + 10);
    if (param_5 == (int *)0x0) {
      return 1;
    }
  } while( true );
}


