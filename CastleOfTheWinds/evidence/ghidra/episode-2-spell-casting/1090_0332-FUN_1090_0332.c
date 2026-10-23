// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:0332; signature and types are provisional.
// Calls: [USER::RELEASECAPTURE, FUN_1090_0e20, FUN_1090_34b8, FUN_1090_355a, FUN_1000_1e12, FUN_1090_3242, FUN_1090_3390, FUN_1090_311a, FUN_1090_0808, FUN_1040_10b6, FUN_1040_0bb6, FUN_1090_0caa, FUN_1040_0066, USER::MESSAGEBEEP, FUN_1090_2ffe]
// Callers: [FUN_1020_04a4]

void __cdecl16far FUN_1090_0332(void)

{
  int iVar1;
  int iVar2;
  undefined2 uVar3;
  int unaff_BP;
  undefined2 local_8;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iVar1 = DAT_10d8_023c;
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  iVar2 = FUN_1040_0066(&local_8,&local_6);
  if (iVar2 == 0) {
    MESSAGEBEEP(0x1040,0);
    return;
  }
  RELEASECAPTURE(0x1040);
  DAT_10d8_0098 = 0;
  FUN_1000_1e12(*(undefined2 *)(DAT_10d8_074e * 0xc + 0x562));
  switch(DAT_10d8_074e) {
  case 2:
    FUN_1090_0caa(local_8,local_6);
    break;
  case 3:
    uVar3 = 0;
    goto LAB_1090_03ea;
  case 6:
    FUN_1090_0e20(local_8,local_6);
    break;
  case 7:
    uVar3 = 1;
    goto LAB_1090_03ea;
  case 0xd:
    uVar3 = 4;
    goto LAB_1090_03ea;
  case 0xf:
    uVar3 = 3;
    goto LAB_1090_03ea;
  case 0x10:
    uVar3 = 2;
    goto LAB_1090_03ea;
  case 0x17:
    FUN_1090_2ffe(local_8,local_6);
    break;
  case 0x18:
    FUN_1090_311a(local_8,local_6);
    break;
  case 0x1c:
    uVar3 = 6;
    goto LAB_1090_03ea;
  case 0x1d:
    uVar3 = 5;
LAB_1090_03ea:
    FUN_1090_0808(local_8,local_6,uVar3);
    break;
  case 0x1f:
    FUN_1090_3242(local_8,local_6);
    break;
  case 0x21:
    FUN_1090_3390(local_8,local_6);
    break;
  case 0x22:
    FUN_1090_355a(local_8,local_6);
    break;
  case 0x23:
    FUN_1090_34b8(local_8,local_6);
  }
  if (iVar1 != 0) {
    uVar3 = FUN_1040_10b6(iVar1,iVar1 >> 0xf);
    FUN_1040_0bb6(0,uVar3);
  }
  DAT_10d8_074e = 0xffff;
  DAT_10d8_0238 = 0;
  return;
}


