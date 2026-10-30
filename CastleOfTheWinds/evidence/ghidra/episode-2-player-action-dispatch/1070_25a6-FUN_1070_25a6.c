// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1070:25a6; signature and types are provisional.
// Calls: [FUN_1028_1608, FUN_1068_0000, FUN_1070_28b6, FUN_1030_0298]
// Callers: [FUN_1068_070a]

void __stdcall16far FUN_1070_25a6(undefined2 param_1,undefined2 param_2,undefined2 param_3)

{
  int *piVar1;
  bool bVar2;
  int *piVar3;
  undefined2 uVar4;
  int iVar5;
  undefined2 uVar6;
  int *local_a;
  undefined2 local_8;
  
  switch(param_3) {
  case 0:
    iVar5 = FUN_1070_28b6(0x13);
    if (iVar5 == 0) {
      return;
    }
    iVar5 = FUN_1070_28b6(0x88);
    if (iVar5 == 0) {
      return;
    }
    if (DAT_10d8_038c == 0) {
      FUN_1030_0298(1,0x39d);
    }
    uVar6 = 10;
    uVar4 = 1;
    break;
  case 1:
    iVar5 = FUN_1070_28b6(0x13);
    if (iVar5 == 0) {
      return;
    }
    iVar5 = FUN_1070_28b6(0x88);
    if (iVar5 == 0) {
      return;
    }
    if (DAT_10d8_038c == 0) {
      FUN_1030_0298(1,0x39e);
    }
    uVar6 = 10;
    uVar4 = 2;
    break;
  case 2:
    iVar5 = FUN_1070_28b6(0x13);
    if (iVar5 == 0) {
      return;
    }
    iVar5 = FUN_1070_28b6(0x88);
    if (iVar5 == 0) {
      return;
    }
    if (DAT_10d8_038c == 0) {
      FUN_1030_0298(1,0x39f);
    }
    uVar6 = 10;
    uVar4 = 3;
    break;
  case 3:
    iVar5 = FUN_1070_28b6(0x13);
    if (iVar5 == 0) {
      return;
    }
    iVar5 = FUN_1070_28b6(0x88);
    if (iVar5 == 0) {
      return;
    }
    if (DAT_10d8_038c == 0) {
      FUN_1030_0298(1,0x3a0);
    }
    uVar6 = 10;
    uVar4 = 4;
    break;
  case 4:
    iVar5 = FUN_1070_28b6(0x13);
    if (iVar5 == 0) {
      return;
    }
    iVar5 = FUN_1070_28b6(0x88);
    if (iVar5 == 0) {
      return;
    }
    if (DAT_10d8_038c == 0) {
      FUN_1030_0298(1,0x3a1);
    }
    uVar6 = 10;
    uVar4 = 5;
    break;
  case 5:
    if (DAT_10d8_4fd2 == (int *)0x0) {
      return;
    }
    bVar2 = false;
    piVar1 = (int *)*DAT_10d8_4fd2;
    iVar5 = *piVar1;
    for (piVar3 = piVar1 + 2; piVar3 < piVar1 + iVar5 + 2; piVar3 = piVar3 + 1) {
      if (*(char *)(*(int *)*piVar3 + 1) == -0x78) {
        local_8 = CONCAT11(*(undefined1 *)(*(int *)*piVar3 + 0x16),
                           *(undefined1 *)(*(int *)*piVar3 + 0x17));
        bVar2 = true;
        break;
      }
    }
    if (!bVar2) {
      return;
    }
    bVar2 = false;
    for (piVar3 = piVar1 + 2; piVar3 < piVar1 + iVar5 + 2; piVar3 = piVar3 + 1) {
      if (*(char *)(*(int *)*piVar3 + 1) == '\x13') {
        bVar2 = true;
        *(undefined1 *)(*(int *)*piVar3 + 0x18) = local_8._1_1_;
        *(undefined1 *)(*(int *)*piVar3 + 0x19) = (undefined1)local_8;
        *(byte *)(*(int *)*piVar3 + 10) = *(byte *)(*(int *)*piVar3 + 10) | 1;
      }
    }
    if (!bVar2) {
      return;
    }
    if (DAT_10d8_038c == 0) {
      FUN_1030_0298(1,0x3a2);
    }
    uVar6 = 1;
    uVar4 = 6;
    break;
  case 6:
    iVar5 = FUN_1070_28b6(0x13);
    if ((iVar5 != 0) && (iVar5 = FUN_1070_28b6(0x88), iVar5 != 0)) {
      piVar1 = (int *)*DAT_10d8_4fd2;
      for (piVar3 = piVar1 + 2; piVar3 < piVar1 + *piVar1 + 2; piVar3 = piVar3 + 1) {
        if (*(char *)(*(int *)*piVar3 + 1) == -0x78) {
          local_8 = (uint)*(byte *)(*(int *)*piVar3 + 0x16);
          local_a = (int *)(uint)*(byte *)(*(int *)*piVar3 + 0x17);
          break;
        }
        local_a = piVar1 + *piVar1 + 2;
      }
      FUN_1028_1608(((undefined2 *)&DAT_10d8_4a66)
                    [*(byte *)((int)(local_a + local_8 * 0x20) * 3 + 0xcf4)]);
      if (DAT_10d8_038c == 0) {
        FUN_1030_0298(1,0x3a3);
      }
    }
  default:
    goto switchD_1070_25c3_default;
  }
  FUN_1068_0000(0,0,uVar4,0x90,uVar6,(undefined2 *)&DAT_10d8_425a,(undefined2 *)&DAT_10d8_4ee6);
switchD_1070_25c3_default:
  return;
}


