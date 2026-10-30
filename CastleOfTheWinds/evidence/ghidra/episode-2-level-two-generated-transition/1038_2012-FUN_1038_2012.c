// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1038:2012; signature and types are provisional.
// Calls: [FUN_1088_135c, FUN_1070_0000, KERNEL::LOCALLOCK, FUN_1078_3abe, FUN_1050_07c0, KERNEL::LOCALUNLOCK, FUN_1068_0000, FUN_1080_1880, FUN_1050_00a8, FUN_1050_0162, FUN_1080_1c88]
// Callers: [FUN_1038_0c6c]

void __stdcall16far FUN_1038_2012(int param_1,int param_2)

{
  undefined1 uVar1;
  int *piVar2;
  undefined2 uVar3;
  int iVar4;
  int unaff_BP;
  undefined2 *puVar5;
  undefined2 uVar6;
  undefined2 local_e;
  int local_c;
  int local_a;
  int local_8;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  if (DAT_10d8_0096 == 6) {
    FUN_1068_0000(0,0,0,0x90,1,(undefined2 *)&DAT_10d8_425a,(undefined2 *)&DAT_10d8_4ee6);
  }
  else if (DAT_10d8_0096 == 0x1b) {
    puVar5 = (undefined2 *)0x216c;
    local_c = 0xb;
    do {
      local_8 = puVar5[2] + param_2;
      uVar6 = 0x1038;
      local_a = puVar5[3] + param_1;
      iVar4 = (local_a + local_8 * 0x40) * 3;
      if (*(char *)(iVar4 + 0xcf4) == '\0') {
        uVar6 = 0x1070;
        uVar1 = FUN_1070_0000(&local_e);
        *(undefined1 *)(iVar4 + 0xcf4) = uVar1;
      }
      else {
        local_e = ((undefined2 *)&DAT_10d8_4a66)[*(byte *)(iVar4 + 0xcf4)];
      }
      LOCALLOCK(uVar6,local_e);
      piVar2 = (int *)FUN_1080_1880(puVar5[1],*puVar5,DAT_10d8_0096);
      *(byte *)(*piVar2 + 0x1b) = *(byte *)(*piVar2 + 0x1b) | 2;
      uVar6 = 0x1038;
      if (puVar5[1] == 0x83) {
        local_6 = FUN_1050_00a8();
        uVar3 = FUN_1050_07c0(6,8,9,DAT_10d8_0096);
        uVar6 = 0x1050;
        FUN_1050_0162(0,0xffff,local_6,uVar3);
        *(undefined2 *)(*piVar2 + 8) = local_6;
      }
      if (piVar2 != (int *)0x0) {
        iVar4 = LOCALLOCK(uVar6,piVar2);
        *(byte *)(iVar4 + 10) = *(byte *)(iVar4 + 10) & 0xfe;
        *(byte *)(iVar4 + 10) = *(byte *)(iVar4 + 10) & 0xf7;
        *(undefined1 *)(iVar4 + 0x16) = 0xff;
        FUN_1078_3abe(local_a,local_8,iVar4);
        LOCALUNLOCK(0x1078,piVar2);
        FUN_1080_1c88(piVar2);
        uVar6 = 0x1088;
        FUN_1088_135c(1,local_a,local_8);
      }
      LOCALUNLOCK(uVar6,local_e);
      puVar5 = puVar5 + 4;
      local_c = local_c + -1;
    } while (local_c != 0);
  }
  return;
}


