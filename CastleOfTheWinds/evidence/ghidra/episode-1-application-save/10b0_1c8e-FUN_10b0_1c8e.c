// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10b0:1c8e; signature and types are provisional.
// Calls: [KERNEL::GLOBALALLOC, FUN_10b0_2d60, KERNEL::GLOBALUNLOCK, KERNEL::GLOBALREALLOC, KERNEL::GLOBALSIZE, KERNEL::GLOBALLOCK, FUN_10b0_2190]
// Callers: [FUN_10b0_01fe, FUN_1050_0494]

undefined2 __cdecl16far FUN_10b0_1c8e(void)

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
  piVar5 = (int *)&DAT_10f8_4962;
  do {
    if (*piVar5 != 0) {
      iVar8 = iVar8 + 1;
    }
    piVar5 = piVar5 + 1;
  } while (piVar5 < (int *)&DAT_10f8_4b60);
  if (DAT_10f8_4eba == (int *)0x0) {
    iVar2 = 0;
  }
  else {
    iVar2 = *(int *)(*DAT_10f8_4eba + 2);
  }
  uVar12 = 0x42;
  iVar8 = iVar2 * -0x1d + iVar8 * 0x4b;
  DAT_10f8_0cc8 = CONCAT11((char)((uint)iVar8 >> 8) + '6',(char)iVar8);
  DAT_10f8_0cca = GLOBALALLOC(unaff_CS,DAT_10f8_0cc8,0);
  if (DAT_10f8_0cca == 0) {
    uVar12 = 0;
  }
  else {
    DAT_10f8_0cc8 = GLOBALSIZE(0x2cf0,DAT_10f8_0cca,uVar12);
    DAT_10f8_0cc6 = 0;
    puVar9 = (undefined2 *)GLOBALLOCK(0x2cf0,DAT_10f8_0cca);
    uVar12 = DAT_10f8_3cfc;
    uVar3 = (undefined2)((ulong)puVar9 >> 0x10);
    *puVar9 = DAT_10f8_3cfa;
    ((undefined2 *)puVar9)[1] = uVar12;
    DAT_10f8_0cc6 = DAT_10f8_0cc6 + 4;
    puVar10 = (undefined2 *)
              FUN_10b0_2d60(10,(undefined2 *)&DAT_10f8_4de0,0x10f8,(undefined2 *)puVar9 + 2,uVar3);
    uVar12 = (undefined2)((ulong)puVar10 >> 0x10);
    puVar9 = (undefined2 *)CONCAT22(uVar12,(undefined2 *)puVar10 + 1);
    *puVar10 = DAT_10f8_4154;
    DAT_10f8_0cc6 = DAT_10f8_0cc6 + 2;
    if (DAT_10f8_4154 != (undefined2 *)0x0) {
      iVar8 = 0xe;
      if (1 < *(uint *)*DAT_10f8_4154) {
        iVar8 = *(int *)*DAT_10f8_4154 * 10 + 4;
      }
      puVar9 = (undefined2 *)
               FUN_10b0_2d60(iVar8,(int *)*DAT_10f8_4154,0x10f8,(undefined2 *)puVar10 + 1,uVar12);
    }
    local_14 = (undefined2)((ulong)puVar9 >> 0x10);
    puVar7 = (undefined2 *)puVar9;
    iVar8 = 0;
    do {
      cVar1 = *(char *)(iVar8 + 0xce2);
      iVar2 = 1;
      for (pcVar4 = (char *)(iVar8 + 0xce5);
          pcVar4 < (char *)CONCAT11((char)((uint)(iVar8 + 0xce2) >> 8) + '0',(char)(iVar8 + 0xce2));
          pcVar4 = pcVar4 + 3) {
        if ((cVar1 == *pcVar4) && (iVar2 != 0xff)) {
          iVar2 = iVar2 + 1;
        }
        else {
          pcVar6 = (char *)((int)puVar7 + 1);
          *(char *)puVar7 = (char)iVar2;
          puVar7 = puVar7 + 1;
          *pcVar6 = cVar1;
          DAT_10f8_0cc6 = DAT_10f8_0cc6 + 2;
          cVar1 = *pcVar4;
          iVar2 = 1;
        }
      }
      pcVar4 = (char *)((int)puVar7 + 1);
      *(char *)puVar7 = (char)iVar2;
      puVar7 = puVar7 + 1;
      *pcVar4 = cVar1;
      DAT_10f8_0cc6 = DAT_10f8_0cc6 + 2;
      iVar8 = iVar8 + 1;
    } while (iVar8 < 3);
    uVar11 = FUN_10b0_2d60(0x200,(undefined2 *)&DAT_10f8_4960,0x10f8,puVar7,local_14);
    local_c = (int *)&DAT_10f8_4962;
    do {
      if ((int *)*local_c != (int *)0x0) {
        piVar5 = (int *)*(int *)*local_c;
        uVar11 = FUN_10b0_2d60(8,piVar5,0x10f8,uVar11);
        if (*piVar5 != 0) {
          iVar8 = *(int *)*piVar5;
          local_a = 0x26;
          if (1 < *(byte *)(iVar8 + 0x12)) {
            local_a = (uint)*(byte *)(iVar8 + 0x12) * 4 + 0x22;
          }
          uVar11 = FUN_10b0_2d60(local_a,iVar8,0x10f8,uVar11);
          if (*(int *)(iVar8 + 8) != 0) {
            uVar11 = FUN_10b0_2190(uVar11,*(int *)(iVar8 + 8));
          }
        }
        if (piVar5[1] != 0) {
          uVar11 = FUN_10b0_2190(uVar11,piVar5[1]);
        }
      }
      local_c = local_c + 1;
    } while (local_c < (int *)&DAT_10f8_4b60);
    GLOBALUNLOCK(0x2cf0,DAT_10f8_0cca);
    uVar12 = GLOBALREALLOC(0x2cf0,0x42,DAT_10f8_0cc6,0);
    ((undefined2 *)&DAT_10f8_3d8c)[DAT_10f8_0096 * 0x12] = uVar12;
    uVar12 = 1;
  }
  return uVar12;
}


