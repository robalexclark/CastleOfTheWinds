// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1050:0326; signature and types are provisional.
// Calls: [FUN_1048_0000, FUN_1060_0808, FUN_1030_00ca]
// Callers: [FUN_1050_17b0, FUN_1050_0162, FUN_1040_18f4]

undefined2 __stdcall16far
FUN_1050_0326(uint param_1,int param_2,uint param_3,int param_4,int *param_5)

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
  uStack_4 = 0x10d8;
  do {
    iVar1 = *param_5;
    bVar4 = param_5 == DAT_10d8_4ef0;
    if (bVar4) {
      uVar2 = *(int *)(iVar1 + 0x16) << 1 | (uint)(*(int *)(iVar1 + 0x14) < 0);
      uVar3 = *(int *)(iVar1 + 0xe) + param_4 + (uint)CARRY2(*(uint *)(iVar1 + 0xc),param_3);
      if ((uVar3 <= uVar2) &&
         ((uVar3 < uVar2 || (*(uint *)(iVar1 + 0xc) + param_3 <= (uint)(*(int *)(iVar1 + 0x14) * 2))
          ))) goto LAB_1050_037a;
LAB_1050_0426:
      if ((DAT_10d8_4fcf & 0x80) != 0) {
        return 0;
      }
      iVar1 = (-(uint)!bVar4 & 0xff7b) + 0x343;
LAB_1050_03f1:
      local_6 = param_5;
      iVar1 = FUN_1048_0000(auStack_107 + 1,iVar1);
      if (!bVar4) {
        FUN_1060_0808(0,0,auStack_107 + iVar1,local_6);
      }
      FUN_1030_00ca(1,auStack_107 + 1);
      return 0;
    }
LAB_1050_037a:
    if (!bVar4) {
      uVar2 = *(int *)(iVar1 + 0xe) + param_4 + (uint)CARRY2(*(uint *)(iVar1 + 0xc),param_3);
      if ((*(uint *)(iVar1 + 0x16) < uVar2) ||
         ((*(uint *)(iVar1 + 0x16) <= uVar2 &&
          (*(uint *)(iVar1 + 0x14) < *(uint *)(iVar1 + 0xc) + param_3)))) goto LAB_1050_0426;
    }
    uVar2 = *(int *)(iVar1 + 0x12) + param_2 + (uint)CARRY2(*(uint *)(iVar1 + 0x10),param_1);
    if ((*(uint *)(iVar1 + 0x1a) < uVar2) ||
       ((*(uint *)(iVar1 + 0x1a) <= uVar2 &&
        (*(uint *)(iVar1 + 0x18) < *(uint *)(iVar1 + 0x10) + param_1)))) {
      if ((DAT_10d8_4fcf & 0x80) != 0) {
        return 0;
      }
      iVar1 = (-(uint)!bVar4 & 0xff79) + 0x344;
      goto LAB_1050_03f1;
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


