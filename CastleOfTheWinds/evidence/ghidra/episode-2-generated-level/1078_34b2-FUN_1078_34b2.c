// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:34b2; signature and types are provisional.
// Calls: [FUN_1070_1bbe, KERNEL::LOCALLOCK, FUN_1040_1176, FUN_1088_1504, KERNEL::LOCALUNLOCK, FUN_1028_1608, FUN_1040_1d70]
// Callers: [FUN_1078_0ed4]

undefined2 __stdcall16far FUN_1078_34b2(void)

{
  int *piVar1;
  bool bVar2;
  undefined2 uVar3;
  int iVar4;
  uint uVar5;
  uint uVar6;
  int iVar7;
  int iVar8;
  int *piVar9;
  undefined2 uVar10;
  int in_stack_0000000a;
  undefined2 in_stack_0000000c;
  undefined2 uVar11;
  
  uVar10 = 0x32f0;
  uVar11 = in_stack_0000000c;
  iVar4 = LOCALLOCK();
  uVar5 = (uint)*(byte *)(iVar4 + 0x16);
  uVar6 = (uint)*(byte *)(iVar4 + 0x17);
  if (in_stack_0000000a == 1) {
    iVar7 = FUN_1040_1176(uVar6,uVar5,DAT_10d8_4e23,DAT_10d8_4e22);
    uVar10 = 0x1088;
    iVar8 = FUN_1088_1504(uVar6,uVar5,DAT_10d8_4e23,DAT_10d8_4e22);
    if (iVar8 != 0) {
      if ((iVar7 == 2) && (*(int *)(iVar4 + 0x1e) == 0)) {
        *(undefined2 *)(iVar4 + 0x1e) = 1;
        uVar10 = 0x1040;
        FUN_1040_1d70(0,0x3a6,0x3a5,DAT_10d8_4fc6);
      }
      else if (iVar7 == 1) {
        bVar2 = true;
        if (DAT_10d8_4fd2 != (int *)0x0) {
          piVar1 = (int *)*DAT_10d8_4fd2;
          piVar9 = piVar1 + 2;
          iVar7 = *piVar1;
          if (piVar9 < piVar1 + iVar7 + 2) {
            bVar2 = true;
            do {
              iVar8 = *(int *)*piVar9;
              if ((*(char *)(iVar8 + 1) != -0x78) &&
                 (iVar8 = FUN_1088_1504(*(undefined1 *)(iVar8 + 0x17),*(undefined1 *)(iVar8 + 0x16),
                                        DAT_10d8_4e23,DAT_10d8_4e22), iVar8 != 0)) {
                bVar2 = false;
                break;
              }
              piVar9 = piVar9 + 1;
            } while (piVar9 < piVar1 + iVar7 + 2);
          }
        }
        uVar10 = 0x1088;
        if (bVar2) {
          FUN_1070_1bbe(1,6,DAT_10d8_4fc6);
          LOCALUNLOCK(0x1070,in_stack_0000000c);
          FUN_1028_1608(((undefined2 *)&DAT_10d8_4a66)
                        [*(byte *)((uVar5 * 0x40 + uVar6) * 3 + 0xcf4)]);
          return 2;
        }
      }
    }
    uVar3 = DAT_10d8_3d0c;
    *(undefined2 *)(iVar4 + 0xe) = DAT_10d8_3d0a;
    *(undefined2 *)(iVar4 + 0x10) = uVar3;
  }
  LOCALUNLOCK(uVar10,in_stack_0000000c,uVar11);
  return 0;
}


