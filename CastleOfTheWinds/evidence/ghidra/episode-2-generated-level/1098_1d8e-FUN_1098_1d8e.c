// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1098:1d8e; signature and types are provisional.
// Calls: [KERNEL::GLOBALREALLOC, FUN_1098_2290, FUN_1098_2e60, KERNEL::GLOBALLOCK, KERNEL::GLOBALUNLOCK, KERNEL::GLOBALSIZE, KERNEL::GLOBALALLOC]
// Callers: [FUN_1038_07d4, FUN_1098_01fe]

undefined2 __cdecl16far FUN_1098_1d8e(void)

{
  char cVar1;
  int iVar2;
  undefined2 uVar3;
  char *pcVar4;
  int *piVar5;
  char *pcVar6;
  undefined2 *puVar7;
  int iVar8;
  undefined2 unaff_CS;
  undefined2 *puVar9;
  undefined2 *puVar10;
  undefined4 uVar11;
  undefined2 uVar12;
  undefined2 local_14;
  int *local_c;
  int local_a;
  
  iVar8 = 0;
  piVar5 = (int *)&DAT_10d8_4a68;
  do {
    if (*piVar5 != 0) {
      iVar8 = iVar8 + 1;
    }
    piVar5 = piVar5 + 1;
  } while (piVar5 < (int *)&DAT_10d8_4c66);
  if (DAT_10d8_4fd2 == (int *)0x0) {
    iVar2 = 0;
  }
  else {
    iVar2 = *(int *)(*DAT_10d8_4fd2 + 2);
  }
  uVar12 = 0x42;
  iVar8 = iVar2 * -0x1d + iVar8 * 0x4b;
  DAT_10d8_0cd4 = CONCAT11((char)((uint)iVar8 >> 8) + '6',(char)iVar8);
  DAT_10d8_0cd6 = GLOBALALLOC(unaff_CS,DAT_10d8_0cd4,0);
  if (DAT_10d8_0cd6 == 0) {
    uVar12 = 0;
  }
  else {
    DAT_10d8_0cd4 = GLOBALSIZE(0x32f0,DAT_10d8_0cd6,uVar12);
    DAT_10d8_0cd2 = 0;
    puVar9 = (undefined2 *)GLOBALLOCK(0x32f0,DAT_10d8_0cd6);
    uVar12 = DAT_10d8_3d0c;
    uVar3 = (undefined2)((ulong)puVar9 >> 0x10);
    *puVar9 = DAT_10d8_3d0a;
    ((undefined2 *)puVar9)[1] = uVar12;
    DAT_10d8_0cd2 = DAT_10d8_0cd2 + 4;
    puVar10 = (undefined2 *)
              FUN_1098_2e60(10,(undefined2 *)&DAT_10d8_4ee6,0x10d8,(undefined2 *)puVar9 + 2,uVar3);
    uVar12 = (undefined2)((ulong)puVar10 >> 0x10);
    puVar9 = (undefined2 *)CONCAT22(uVar12,(undefined2 *)puVar10 + 1);
    *puVar10 = DAT_10d8_425a;
    DAT_10d8_0cd2 = DAT_10d8_0cd2 + 2;
    if (DAT_10d8_425a != (undefined2 *)0x0) {
      iVar8 = 0xe;
      if (1 < *(uint *)*DAT_10d8_425a) {
        iVar8 = *(int *)*DAT_10d8_425a * 10 + 4;
      }
      puVar9 = (undefined2 *)
               FUN_1098_2e60(iVar8,(int *)*DAT_10d8_425a,0x10d8,(undefined2 *)puVar10 + 1,uVar12);
    }
    local_14 = (undefined2)((ulong)puVar9 >> 0x10);
    puVar7 = (undefined2 *)puVar9;
    iVar8 = 0;
    do {
      cVar1 = *(char *)(iVar8 + 0xcf2);
      iVar2 = 1;
      for (pcVar4 = (char *)(iVar8 + 0xcf5);
          pcVar4 < (char *)CONCAT11((char)((uint)(iVar8 + 0xcf2) >> 8) + '0',(char)(iVar8 + 0xcf2));
          pcVar4 = pcVar4 + 3) {
        if ((*pcVar4 == cVar1) && (iVar2 != 0xff)) {
          iVar2 = iVar2 + 1;
        }
        else {
          pcVar6 = (char *)((int)puVar7 + 1);
          *(char *)puVar7 = (char)iVar2;
          puVar7 = puVar7 + 1;
          *pcVar6 = cVar1;
          DAT_10d8_0cd2 = DAT_10d8_0cd2 + 2;
          cVar1 = *pcVar4;
          iVar2 = 1;
        }
      }
      pcVar4 = (char *)((int)puVar7 + 1);
      *(char *)puVar7 = (char)iVar2;
      puVar7 = puVar7 + 1;
      *pcVar4 = cVar1;
      DAT_10d8_0cd2 = DAT_10d8_0cd2 + 2;
      iVar8 = iVar8 + 1;
    } while (iVar8 < 3);
    uVar11 = FUN_1098_2e60(0x200,(undefined2 *)&DAT_10d8_4a66,0x10d8,puVar7,local_14);
    local_c = (int *)&DAT_10d8_4a68;
    do {
      if ((int *)*local_c != (int *)0x0) {
        piVar5 = (int *)*(int *)*local_c;
        uVar11 = FUN_1098_2e60(8,piVar5,0x10d8,uVar11);
        if (*piVar5 != 0) {
          iVar8 = *(int *)*piVar5;
          local_a = 0x26;
          if (1 < *(byte *)(iVar8 + 0x12)) {
            local_a = (uint)*(byte *)(iVar8 + 0x12) * 4 + 0x22;
          }
          uVar11 = FUN_1098_2e60(local_a,iVar8,0x10d8,uVar11);
          if (*(int *)(iVar8 + 8) != 0) {
            uVar11 = FUN_1098_2290(uVar11,*(int *)(iVar8 + 8));
          }
        }
        if (piVar5[1] != 0) {
          uVar11 = FUN_1098_2290(uVar11,piVar5[1]);
        }
      }
      local_c = local_c + 1;
    } while (local_c < (int *)&DAT_10d8_4c66);
    GLOBALUNLOCK(0x32f0,DAT_10d8_0cd6);
    uVar12 = GLOBALREALLOC(0x32f0,0x42,DAT_10d8_0cd2,0);
    ((undefined2 *)&DAT_10d8_3d9c)[DAT_10d8_0096 * 0x12] = uVar12;
    uVar12 = 1;
  }
  return uVar12;
}


