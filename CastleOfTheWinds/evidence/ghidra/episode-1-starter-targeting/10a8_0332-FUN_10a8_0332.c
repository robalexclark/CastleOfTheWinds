// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:0332; signature and types are provisional.
// Calls: [FUN_10a8_3266, FUN_1000_1e2e, USER::MESSAGEBEEP, FUN_10a8_313e, FUN_1058_0066, USER::RELEASECAPTURE, FUN_10a8_0808, FUN_10a8_359c, FUN_10a8_33d2, FUN_10a8_34fa, FUN_10a8_0e20, FUN_10a8_2ffe, FUN_1058_10b8, FUN_10a8_0caa, FUN_1058_0bb0]
// Callers: [FUN_1038_04a4]

void __cdecl16far FUN_10a8_0332(void)

{
  int iVar1;
  int iVar2;
  undefined2 uVar3;
  int unaff_BP;
  undefined2 local_8;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iVar1 = DAT_10f8_032e;
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  iVar2 = FUN_1058_0066(&local_8,&local_6);
  if (iVar2 == 0) {
    MESSAGEBEEP(0x1058,0);
    return;
  }
  RELEASECAPTURE(0x1058);
  DAT_10f8_0098 = 0;
  FUN_1000_1e2e(*(undefined2 *)(DAT_10f8_0830 * 0xc + 0x644));
  switch(DAT_10f8_0830) {
  case 2:
    FUN_10a8_0caa(local_8,local_6);
    break;
  case 3:
    uVar3 = 0;
    goto LAB_10a8_03ea;
  case 6:
    FUN_10a8_0e20(local_8,local_6);
    break;
  case 7:
    uVar3 = 1;
    goto LAB_10a8_03ea;
  case 0xd:
    uVar3 = 4;
    goto LAB_10a8_03ea;
  case 0xf:
    uVar3 = 3;
    goto LAB_10a8_03ea;
  case 0x10:
    uVar3 = 2;
    goto LAB_10a8_03ea;
  case 0x17:
    FUN_10a8_2ffe(local_8,local_6);
    break;
  case 0x18:
    FUN_10a8_313e(local_8,local_6);
    break;
  case 0x1c:
    uVar3 = 6;
    goto LAB_10a8_03ea;
  case 0x1d:
    uVar3 = 5;
LAB_10a8_03ea:
    FUN_10a8_0808(local_8,local_6,uVar3);
    break;
  case 0x1f:
    FUN_10a8_3266(local_8,local_6);
    break;
  case 0x21:
    FUN_10a8_33d2(local_8,local_6);
    break;
  case 0x22:
    FUN_10a8_359c(local_8,local_6);
    break;
  case 0x23:
    FUN_10a8_34fa(local_8,local_6);
  }
  if (iVar1 != 0) {
    uVar3 = FUN_1058_10b8(iVar1,iVar1 >> 0xf);
    FUN_1058_0bb0(0,uVar3);
  }
  DAT_10f8_0830 = 0xffff;
  DAT_10f8_032a = 0;
  return;
}


