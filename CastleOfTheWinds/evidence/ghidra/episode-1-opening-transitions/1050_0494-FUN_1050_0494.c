// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1050:0494; signature and types are provisional.
// Calls: [FUN_1050_0694, FUN_10a0_212a, FUN_1050_0664, FUN_10b0_1c8e, FUN_10b0_2776, FUN_10a0_20f2, FUN_1050_1b22, KERNEL::GLOBALFREE, FUN_1040_0780, FUN_1058_04f4, FUN_1048_057e, FUN_10b0_24c2, FUN_1050_0714, FUN_1050_1af4, FUN_10b0_2d28, FUN_10b0_1efc, FUN_10a0_1326, KERNEL::LOCALLOCK, USER::SETSCROLLRANGE, FUN_1090_18fe, KERNEL::LOCALUNLOCK, FUN_1098_1228]
// Callers: [CREATECHARDLGPROC, FUN_1080_070a, FUN_1050_09c4, FUN_1088_0b70]

void __stdcall16far FUN_1050_0494(int param_1,int param_2,int param_3)

{
  int iVar1;
  uint extraout_DX;
  uint uVar2;
  uint uVar3;
  int unaff_BP;
  undefined2 uVar4;
  undefined2 uVar5;
  int local_e;
  uint local_c;
  uint local_a;
  uint local_8;
  uint local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  if (DAT_10f8_4eb6 == '\x01') {
    FUN_1050_0664();
    if (DAT_10f8_4c6e == 0) {
      iVar1 = FUN_10b0_1c8e();
      if (iVar1 == 0) goto LAB_1050_04be;
    }
    else {
LAB_1050_04be:
      FUN_10b0_24c2();
    }
    FUN_1050_1b22();
    FUN_1050_1af4();
    FUN_10a0_20f2();
  }
  DAT_10f8_0096 = param_3;
  FUN_10a0_212a();
  DAT_10f8_0480 = (uint)*(byte *)(param_3 * 0x24 + 0x3d90);
  DAT_10f8_0482 = (uint)*(byte *)(param_3 * 0x24 + 0x3d91);
  uVar5 = DAT_10f8_4eae;
  SETSCROLLRANGE(0x10a0,0,DAT_10f8_0480 - DAT_10f8_4d68,0,1);
  uVar4 = DAT_10f8_4eae;
  SETSCROLLRANGE(0x2cf0,0,DAT_10f8_0482 - DAT_10f8_495e,0,0);
  uVar2 = extraout_DX;
  if (DAT_10f8_0486 == 0) {
LAB_1050_058a:
    local_8 = FUN_10b0_1efc(uVar4,uVar5);
    uVar3 = uVar2 | local_8;
    local_6 = uVar2;
    if (uVar3 != 0) goto LAB_1050_05b0;
    local_8 = FUN_10b0_2776();
    local_6 = uVar3;
    if (uVar3 != 0 || local_8 != 0) goto LAB_1050_05b0;
  }
  else {
    uVar2 = (uint)((ulong)((long)DAT_10f8_0096 * 0x24) >> 0x10);
    local_e = (int)((long)DAT_10f8_0096 * 0x24);
    if (*(int *)(local_e + 0x3d86) != 2) goto LAB_1050_058a;
    DAT_10f8_0486 = 0;
    if (*(int *)((int)(undefined2 *)&DAT_10f8_3d8c + local_e) != 0) {
      GLOBALFREE(0x2cf0,*(undefined2 *)((int)(undefined2 *)&DAT_10f8_3d8c + local_e));
      local_e = DAT_10f8_0096 * 0x24;
      ((undefined2 *)&DAT_10f8_3d8c)[DAT_10f8_0096 * 0x12] = 0;
    }
    if (*(int *)((int)(undefined2 *)&DAT_10f8_3d8e + local_e) != 0) {
      FUN_10b0_2d28(*(undefined2 *)((int)(undefined2 *)&DAT_10f8_3d8e + local_e));
      ((undefined2 *)&DAT_10f8_3d8e)[DAT_10f8_0096 * 0x12] = 0;
    }
  }
  FUN_1050_0694(DAT_10f8_0096);
LAB_1050_05b0:
  if (param_2 == -1) {
    FUN_1058_04f4(1,&local_c,&local_a);
  }
  else {
    iVar1 = (DAT_10f8_0096 * 9 + param_2) * 4;
    local_a = (uint)*(byte *)(iVar1 + 0x3d92);
    local_c = (uint)*(byte *)(iVar1 + 0x3d93);
  }
  FUN_1040_0780(local_c,local_a);
  FUN_1050_0714(local_8,local_6,DAT_10f8_0096);
  if (param_1 != 0) {
    iVar1 = LOCALLOCK(0x1040,param_1);
    *(undefined1 *)(iVar1 + 0x16) = 0xff;
    FUN_1090_18fe(local_c,local_a,iVar1);
    *(byte *)(iVar1 + 0xb) = *(byte *)(iVar1 + 0xb) | 4;
    LOCALUNLOCK(0x1090,param_1);
    FUN_1098_1228(param_1);
    FUN_10a0_1326(1,local_c,local_a);
  }
  FUN_1048_057e(4);
  return;
}


